using System.Runtime.InteropServices;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;
using SharpGen.Runtime;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;

namespace Drona.Windows.Interop.Capture;

public sealed class DxgiDesktopDuplicationCapture : IDisplayCapture
{
    public CapturedImage Capture(DisplayInfo display, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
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
                            return CaptureOutput(adapter, output, display, cancellationToken);
                        }
                    }
                }
            }
            throw new ScreenCaptureException(CaptureFailure.WrongAdapter, "No DXGI output matches this display.");
        }
        catch (SharpGenException exception)
        {
            throw new ScreenCaptureException(Failure(exception.HResult), "Desktop duplication is unavailable.", exception);
        }
    }

    private static CapturedImage CaptureOutput(IDXGIAdapter1 adapter, IDXGIOutput output, DisplayInfo display, CancellationToken cancellationToken)
    {
        D3D11.D3D11CreateDevice(adapter, DriverType.Unknown, DeviceCreationFlags.BgraSupport,
            [FeatureLevel.Level_11_0, FeatureLevel.Level_10_1, FeatureLevel.Level_10_0],
            out ID3D11Device device, out _, out ID3D11DeviceContext context).CheckError();
        using (device)
        using (context)
        using (var output1 = output.QueryInterface<IDXGIOutput1>())
        using (var duplication = output1.DuplicateOutput(device))
        {
            for (var attempt = 0; attempt < 3; attempt++)
            {
                var acquired = duplication.AcquireNextFrame(25, out var info, out var resource);
                if (acquired.Failure)
                {
                    if (Failure(acquired.Code) == CaptureFailure.Timeout) { continue; }
                    throw new ScreenCaptureException(Failure(acquired.Code), "Could not acquire a desktop frame.");
                }
                try
                {
                    using (resource)
                    {
                        if (info.LastPresentTime == 0 && info.AccumulatedFrames == 0) { continue; }
                        if (info.ProtectedContentMaskedOut) { throw new ScreenCaptureException(CaptureFailure.ProtectedContent, "Protected desktop content was masked."); }
                        cancellationToken.ThrowIfCancellationRequested();
                        using var texture = resource.QueryInterface<ID3D11Texture2D>();
                        var description = texture.Description;
                        if (description.Width != display.Bounds.Width || description.Height != display.Bounds.Height)
                        {
                            throw new ScreenCaptureException(CaptureFailure.Unsupported, "Rotated or resized DXGI output requires GDI fallback.");
                        }
                        description.Usage = ResourceUsage.Staging;
                        description.BindFlags = BindFlags.None;
                        description.CPUAccessFlags = CpuAccessFlags.Read;
                        description.MiscFlags = ResourceOptionFlags.None;
                        using var staging = device.CreateTexture2D(description);
                        context.CopyResource(staging, texture);
                        context.Map(staging, 0, MapMode.Read, Vortice.Direct3D11.MapFlags.None, out var mapped).CheckError();
                        try
                        {
                            var stride = checked(display.Bounds.Width * 4);
                            var bytes = new byte[checked(stride * display.Bounds.Height)];
                            for (var row = 0; row < display.Bounds.Height; row++)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                Marshal.Copy(mapped.DataPointer + checked((int)mapped.RowPitch * row), bytes, row * stride, stride);
                            }
                            for (var offset = 3; offset < bytes.Length; offset += 4) { bytes[offset] = 255; }
                            var hasColor = false;
                            for (var offset = 0; offset < bytes.Length; offset += 4)
                            {
                                if ((bytes[offset] | bytes[offset + 1] | bytes[offset + 2]) == 0) { continue; }
                                hasColor = true;
                                break;
                            }
                            if (!hasColor)
                            {
                                throw new ScreenCaptureException(CaptureFailure.Unsupported,
                                    $"Empty duplication frame: format={description.Format}, rowPitch={mapped.RowPitch}, presentTime={info.LastPresentTime}, accumulatedFrames={info.AccumulatedFrames}.");
                            }
                            return new CapturedImage(bytes, display.Bounds.Width, display.Bounds.Height, stride, display.Scale);
                        }
                        finally { context.Unmap(staging, 0); }
                    }
                }
                finally { duplication.ReleaseFrame(); }
            }
            throw new ScreenCaptureException(CaptureFailure.Timeout, "No updated desktop image arrived within the capture budget.");
        }
    }

    private static CaptureFailure Failure(int code) => unchecked((uint)code) switch
    {
        0x887A0026 => CaptureFailure.AccessLost,
        0x887A0027 => CaptureFailure.Timeout,
        0x887A0022 => CaptureFailure.OutputBusy,
        0x80070005 => CaptureFailure.PermissionDenied,
        _ => CaptureFailure.Unsupported,
    };
    [StructLayout(LayoutKind.Sequential)] private struct Point { public int X, Y; }
    [DllImport("user32.dll")] private static extern nint MonitorFromPoint(Point point, uint flags);
}
