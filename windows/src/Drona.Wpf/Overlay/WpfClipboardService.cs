using System.IO;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drona.Core.Abstractions;
using Drona.Core.Application.Export;

namespace Drona.Wpf.Overlay;

// Write-only (C-PRIV-1): nothing here ever reads the clipboard.
public sealed class WpfClipboardService : IClipboardService
{
    private const int ClipboardCantOpen = unchecked((int)0x800401D0);

    // Spec 3.9: about 3 tries over 300 ms before giving up.
    public const int Attempts = 3;
    public static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(150);

    private readonly Action<DataObject> _publish;
    private readonly Action<TimeSpan> _sleep;

    public WpfClipboardService() : this(data => Clipboard.SetDataObject(data, copy: true), Thread.Sleep)
    {
    }

    public WpfClipboardService(Action<DataObject> publish, Action<TimeSpan> sleep)
    {
        _publish = publish;
        _sleep = sleep;
    }

    public void SetImage(CapturedImage image, byte[] png)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(png);
        ExceptionDispatchInfo? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                var data = Build(image, png);
                Retry(() => _publish(data), _sleep);
            }
            catch (Exception exception) { failure = ExceptionDispatchInfo.Capture(exception); }
        }) { IsBackground = true, Name = "Drona clipboard" };
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
        worker.Join();
        failure?.Throw();
    }

    // Registered "PNG" format for apps that read it, plus an opaque Bgr32 bitmap for the classic format
    // (an alpha channel shows as black in some apps).
    public static DataObject Build(CapturedImage image, byte[] png)
    {
        var decoder = BitmapDecoder.Create(new MemoryStream(png), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        if (frame.PixelWidth != image.Width || frame.PixelHeight != image.Height)
        {
            throw new InvalidOperationException("The composed image does not match the captured display size.");
        }

        var opaque = new FormatConvertedBitmap(frame, PixelFormats.Bgr32, null, 0);
        opaque.Freeze();
        var data = new DataObject();
        data.SetData("PNG", new MemoryStream(png));
        data.SetImage(opaque);
        return data;
    }

    public static void Retry(Action attempt, Action<TimeSpan> sleep)
    {
        for (var tries = 1; ; tries++)
        {
            try
            {
                attempt();
                return;
            }
            catch (COMException exception) when (exception.HResult == ClipboardCantOpen)
            {
                if (tries >= Attempts)
                {
                    throw new IOException("the clipboard is in use by another app.", exception);
                }

                sleep(RetryDelay);
            }
        }
    }
}
