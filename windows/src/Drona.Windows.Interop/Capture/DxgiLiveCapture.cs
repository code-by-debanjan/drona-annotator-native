using System.Diagnostics;
using System.Runtime.InteropServices;
using Drona.Core.Abstractions;
using Drona.Core.Domain.Displays;
using SharpGen.Runtime;
using Vortice;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;

namespace Drona.Windows.Interop.Capture;

// Spec 3.8a, candidate A: one worker thread per display mirrors the desktop with DXGI Desktop Duplication.
// The caller keeps Drona's windows excluded from capture for the whole feed, so no marks or toolbar are mirrored.
public sealed class DxgiLiveCapture(IDisplayCapture? seedCapture = null, int framesPerSecond = 30) : ILiveBackgroundSource
{
    private const int MaxConsecutiveAccessLosses = 5;
    private readonly IDisplayCapture _seed = seedCapture ?? new GdiCapture();
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(1.0 / Math.Clamp(framesPerSecond, 1, 60));
    private CancellationTokenSource? _cancellation;

    public event EventHandler<LiveFrame>? FrameReady;
    public event Action<Exception>? Failed;

    public Task StartAsync(DisplayInfo display, CancellationToken cancellationToken)
    {
        Stop();
        var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _cancellation = cancellation;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        new Thread(() => Run(display, cancellation, started)) { IsBackground = true, Name = "Drona live capture" }.Start();
        return started.Task;
    }

    public void Stop()
    {
        var cancellation = _cancellation;
        _cancellation = null;
        cancellation?.Cancel();
    }

    private void Run(DisplayInfo display, CancellationTokenSource cancellation, TaskCompletionSource started)
    {
        var token = cancellation.Token;
        try
        {
            var width = display.Bounds.Width;
            var height = display.Bounds.Height;
            var stride = checked(width * 4);
            var pixels = new byte[checked(stride * height)];
            var whole = new PixelRect(0, 0, width, height);
            var losses = 0;
            while (!token.IsCancellationRequested)
            {
                using var session = DuplicationSession.Open(display);
                // Duplication reports only changes, so every (re)start first shows a full picture.
                var seed = _seed.Capture(display, token);
                for (var row = 0; row < height; row++) { Buffer.BlockCopy(seed.Bgra, row * seed.Stride, pixels, row * stride, stride); }
                FrameReady?.Invoke(this, new LiveFrame(width, height, stride, pixels, whole));
                started.TrySetResult();

                var lifetime = Stopwatch.StartNew();
                if (!Pump(session, pixels, display, token)) { break; }
                losses = lifetime.Elapsed > TimeSpan.FromSeconds(5) ? 1 : losses + 1;
                if (losses > MaxConsecutiveAccessLosses) { throw new ScreenCaptureException(CaptureFailure.AccessLost, "Desktop duplication was lost repeatedly."); }
                if (token.WaitHandle.WaitOne(200)) { break; }
            }
            started.TrySetResult();
        }
        catch (OperationCanceledException) { started.TrySetCanceled(token); }
        catch (SharpGenException exception)
        {
            Fail(new ScreenCaptureException(Failure(exception.HResult), "Desktop duplication is unavailable.", exception), started, token);
        }
        catch (Exception exception) { Fail(exception, started, token); }
        finally { cancellation.Dispose(); }
    }

    private void Fail(Exception exception, TaskCompletionSource started, CancellationToken token)
    {
        // Before the first picture the caller gets the exception from StartAsync; afterwards it arrives as Failed.
        if (started.TrySetException(exception) || token.IsCancellationRequested) { return; }
        Failed?.Invoke(exception);
    }

    // Returns true when the duplication was lost (recreate it), false when the feed was stopped.
    private bool Pump(DuplicationSession session, byte[] pixels, DisplayInfo display, CancellationToken token)
    {
        var width = display.Bounds.Width;
        var height = display.Bounds.Height;
        var stride = width * 4;
        var clock = Stopwatch.StartNew();
        var lastPublished = TimeSpan.Zero;
        while (!token.IsCancellationRequested)
        {
            var wait = _interval - (clock.Elapsed - lastPublished);
            if (wait > TimeSpan.Zero && token.WaitHandle.WaitOne(wait)) { return false; }

            var acquired = session.Duplication.AcquireNextFrame(100, out var info, out var resource);
            if (acquired.Failure)
            {
                switch (Failure(acquired.Code))
                {
                    case CaptureFailure.Timeout: continue;
                    case CaptureFailure.AccessLost: return true;
                    default: throw new ScreenCaptureException(Failure(acquired.Code), "Could not acquire a desktop frame.");
                }
            }

            PixelRect? changed = null;
            try
            {
                using (resource)
                {
                    // Cursor-only updates carry no metadata, and an unpresented first frame holds no picture yet.
                    if (info.TotalMetadataBufferSize == 0 || (info.LastPresentTime == 0 && info.AccumulatedFrames == 0)) { continue; }
                    var bounds = ChangedBounds(session.Duplication, info.TotalMetadataBufferSize, width, height);
                    if (bounds.Width <= 0 || bounds.Height <= 0) { continue; }
                    using var texture = resource.QueryInterface<ID3D11Texture2D>();
                    var description = texture.Description;
                    if (description.Width != width || description.Height != height)
                    {
                        throw new ScreenCaptureException(CaptureFailure.Unsupported, "Rotated or resized DXGI output is not mirrored.");
                    }
                    session.Staging ??= CreateStaging(session.Device, description);
                    session.Context.CopyResource(session.Staging, texture);
                    session.Context.Map(session.Staging, 0, MapMode.Read, Vortice.Direct3D11.MapFlags.None, out var mapped).CheckError();
                    try
                    {
                        for (var row = bounds.Y; row < bounds.Y + bounds.Height; row++)
                        {
                            Marshal.Copy(mapped.DataPointer + checked((int)mapped.RowPitch * row) + bounds.X * 4, pixels, row * stride + bounds.X * 4, bounds.Width * 4);
                        }
                    }
                    finally { session.Context.Unmap(session.Staging, 0); }
                    changed = bounds;
                }
            }
            finally { session.Duplication.ReleaseFrame(); }

            if (changed is { } rectangle)
            {
                lastPublished = clock.Elapsed;
                FrameReady?.Invoke(this, new LiveFrame(width, height, stride, pixels, rectangle));
            }
        }
        return false;
    }

    // The union of the dirty and move-destination rectangles; the whole frame when they cannot be listed.
    private static PixelRect ChangedBounds(IDXGIOutputDuplication duplication, uint metadataSize, int width, int height)
    {
        var whole = new PixelRect(0, 0, width, height);
        var dirty = new RawRect[Math.Max(1, metadataSize / (uint)Marshal.SizeOf<RawRect>())];
        if (duplication.GetFrameDirtyRects((uint)(dirty.Length * Marshal.SizeOf<RawRect>()), dirty, out var dirtyBytes).Failure) { return whole; }
        var moves = new OutduplMoveRect[Math.Max(1, metadataSize / (uint)Marshal.SizeOf<OutduplMoveRect>())];
        if (duplication.GetFrameMoveRects((uint)(moves.Length * Marshal.SizeOf<OutduplMoveRect>()), moves, out var moveBytes).Failure) { return whole; }

        int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
        void Include(RawRect rect)
        {
            left = Math.Min(left, rect.Left);
            top = Math.Min(top, rect.Top);
            right = Math.Max(right, rect.Right);
            bottom = Math.Max(bottom, rect.Bottom);
        }
        for (var index = 0; index < dirtyBytes / Marshal.SizeOf<RawRect>(); index++) { Include(dirty[index]); }
        for (var index = 0; index < moveBytes / Marshal.SizeOf<OutduplMoveRect>(); index++) { Include(moves[index].DestinationRect); }
        left = Math.Clamp(left, 0, width);
        top = Math.Clamp(top, 0, height);
        right = Math.Clamp(right, 0, width);
        bottom = Math.Clamp(bottom, 0, height);
        return right > left && bottom > top ? new PixelRect(left, top, right - left, bottom - top) : new PixelRect(0, 0, 0, 0);
    }

    private static ID3D11Texture2D CreateStaging(ID3D11Device device, Texture2DDescription description)
    {
        description.Usage = ResourceUsage.Staging;
        description.BindFlags = BindFlags.None;
        description.CPUAccessFlags = CpuAccessFlags.Read;
        description.MiscFlags = ResourceOptionFlags.None;
        return device.CreateTexture2D(description);
    }

    private static CaptureFailure Failure(int code) => unchecked((uint)code) switch
    {
        0x887A0026 => CaptureFailure.AccessLost,
        0x887A0027 => CaptureFailure.Timeout,
        0x887A0022 => CaptureFailure.OutputBusy,
        0x80070005 => CaptureFailure.PermissionDenied,
        _ => CaptureFailure.Unsupported,
    };

    private sealed class DuplicationSession : IDisposable
    {
        private DuplicationSession(ID3D11Device device, ID3D11DeviceContext context, IDXGIOutputDuplication duplication)
        {
            Device = device;
            Context = context;
            Duplication = duplication;
        }

        public ID3D11Device Device { get; }
        public ID3D11DeviceContext Context { get; }
        public IDXGIOutputDuplication Duplication { get; }
        public ID3D11Texture2D? Staging { get; set; }

        public static DuplicationSession Open(DisplayInfo display)
        {
            using var factory = DXGI.CreateDXGIFactory1<IDXGIFactory1>();
            var monitor = MonitorFromPoint(new Point { X = display.Bounds.X + display.Bounds.Width / 2, Y = display.Bounds.Y + display.Bounds.Height / 2 }, 2);
            for (uint adapterIndex = 0; factory.EnumAdapters1(adapterIndex, out var adapter).Success; adapterIndex++)
            {
                using (adapter)
                {
                    for (uint outputIndex = 0; adapter.EnumOutputs(outputIndex, out var output).Success; outputIndex++)
                    {
                        using (output)
                        {
                            if (output.Description.Monitor != monitor) { continue; }
                            D3D11.D3D11CreateDevice(adapter, DriverType.Unknown, DeviceCreationFlags.BgraSupport,
                                [FeatureLevel.Level_11_0, FeatureLevel.Level_10_1, FeatureLevel.Level_10_0],
                                out ID3D11Device device, out _, out ID3D11DeviceContext context).CheckError();
                            try
                            {
                                using var output1 = output.QueryInterface<IDXGIOutput1>();
                                return new DuplicationSession(device, context, output1.DuplicateOutput(device));
                            }
                            catch
                            {
                                context.Dispose();
                                device.Dispose();
                                throw;
                            }
                        }
                    }
                }
            }
            throw new ScreenCaptureException(CaptureFailure.WrongAdapter, "No DXGI output matches this display.");
        }

        public void Dispose()
        {
            Staging?.Dispose();
            Duplication.Dispose();
            Context.Dispose();
            Device.Dispose();
        }
    }

    [StructLayout(LayoutKind.Sequential)] private struct Point { public int X, Y; }
    [DllImport("user32.dll")] private static extern nint MonitorFromPoint(Point point, uint flags);
}
