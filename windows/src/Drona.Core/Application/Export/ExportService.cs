using System.Globalization;
using Drona.Core.Abstractions;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;

namespace Drona.Core.Application.Export;

public sealed record ExportResult(bool Success, string? Path = null, string? Error = null, bool Cancelled = false);

public sealed class ExportService(IScreenCaptureService captureService, IExportCompositor compositor, IAppPaths paths, TimeProvider? clock = null, IClipboardService? clipboard = null)
{
    public event EventHandler<ExportResult>? Completed;

    // PNG to Pictures/Drona. boardBackground (a #RRGGBB color) means a whiteboard is shown on this display:
    // no screen capture, the image is the board color plus its marks.
    public Task<ExportResult> SaveAsync(DisplayInfo display, IReadOnlyList<Shape> shapes, CancellationToken cancellationToken = default, string? boardBackground = null) =>
        RunAsync(display, shapes, (_, png, token) => WritePngAsync(display, png, token), cancellationToken, boardBackground);

    // Same capture and compositing as SaveAsync; the image goes to the clipboard and no file is written.
    public Task<ExportResult> CopyAsync(DisplayInfo display, IReadOnlyList<Shape> shapes, CancellationToken cancellationToken = default, string? boardBackground = null) =>
        RunAsync(display, shapes, (capture, png, _) =>
        {
            if (clipboard is null) { throw new InvalidOperationException("Clipboard is not available."); }
            clipboard.SetImage(capture, png);
            return Task.FromResult(new ExportResult(true));
        }, cancellationToken, boardBackground);

    private async Task<ExportResult> RunAsync(DisplayInfo display, IReadOnlyList<Shape> shapes,
        Func<CapturedImage, byte[], CancellationToken, Task<ExportResult>> finish, CancellationToken cancellationToken, string? boardBackground)
    {
        ArgumentNullException.ThrowIfNull(display);
        ArgumentNullException.ThrowIfNull(shapes);
        var snapshot = shapes.ToArray();
        var context = SynchronizationContext.Current;
        var result = await Task.Run(async () =>
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var capture = boardBackground is null
                    ? await captureService.CaptureAsync(display, cancellationToken).ConfigureAwait(false)
                    : SolidImage(display, boardBackground);
                capture.Validate();
                if (capture.Width != display.Bounds.Width || capture.Height != display.Bounds.Height || Math.Abs(capture.Scale - display.Scale) > 0.000001)
                {
                    throw new InvalidOperationException("Captured image does not match the selected display's size and scale.");
                }
                cancellationToken.ThrowIfCancellationRequested();
                var png = await compositor.ComposeAsync(capture, snapshot, cancellationToken).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                return await finish(capture, png, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { return new ExportResult(false, Error: "Export cancelled.", Cancelled: true); }
            catch (Exception exception) { return new ExportResult(false, Error: exception.Message); }
        }, CancellationToken.None).ConfigureAwait(false);
        if (context is null) { Completed?.Invoke(this, result); }
        else { context.Post(_ => Completed?.Invoke(this, result), null); }
        return result;
    }

    private static CapturedImage SolidImage(DisplayInfo display, string hex)
    {
        var color = CustomColor.Parse(hex) ?? WhiteboardController.DefaultColor;
        var stride = checked(display.Bounds.Width * 4);
        var pixels = new byte[checked((long)stride * display.Bounds.Height)];
        var blue = Convert.ToByte(color.Substring(5, 2), 16);
        var green = Convert.ToByte(color.Substring(3, 2), 16);
        var red = Convert.ToByte(color.Substring(1, 2), 16);
        for (var offset = 0; offset < pixels.Length; offset += 4)
        {
            pixels[offset] = blue;
            pixels[offset + 1] = green;
            pixels[offset + 2] = red;
            pixels[offset + 3] = 255;
        }

        return new CapturedImage(pixels, display.Bounds.Width, display.Bounds.Height, stride, display.Scale);
    }

    private async Task<ExportResult> WritePngAsync(DisplayInfo display, byte[] png, CancellationToken cancellationToken)
    {
        string? temporary = null;
        try
        {
            Directory.CreateDirectory(paths.ExportsDirectory);
            var stamp = (clock ?? TimeProvider.System).GetLocalNow().ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            var name = new string(display.Name.Take(64).Select(character => char.IsLetterOrDigit(character) || character is '-' or '_' ? character : '_').ToArray()).Trim('_');
            if (name.Length == 0) { name = "Display"; }
            var destination = Path.Combine(paths.ExportsDirectory, $"Drona_{stamp}_{name}.png");
            temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            await File.WriteAllBytesAsync(temporary, png, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, destination, overwrite: false);
            temporary = null;
            return new ExportResult(true, destination);
        }
        finally
        {
            if (temporary is not null)
            {
                try { File.Delete(temporary); }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
            }
        }
    }
}