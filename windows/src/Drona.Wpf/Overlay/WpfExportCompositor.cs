using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drona.Core.Abstractions;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Shapes;
using Drona.Wpf.Rendering;

namespace Drona.Wpf.Overlay;

public sealed class WpfExportCompositor : IExportCompositor
{
    public Task<byte[]> ComposeAsync(CapturedImage capture, IReadOnlyList<Shape> shapes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(shapes);
        capture.Validate();
        if (cancellationToken.IsCancellationRequested) { return Task.FromCanceled<byte[]>(cancellationToken); }
        var snapshot = shapes.ToArray();
        var pixels = capture.Bgra.ToArray();
        var completion = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var worker = new Thread(() =>
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var image = BitmapSource.Create(capture.Width, capture.Height, 96, 96, PixelFormats.Bgra32, null, pixels, capture.Stride);
                image.Freeze();
                var root = new ContainerVisual();
                var background = new DrawingVisual();
                using (var context = background.RenderOpen())
                {
                    context.DrawImage(image, new Rect(0, 0, capture.Width / capture.Scale, capture.Height / capture.Scale));
                }
                root.Children.Add(background);
                foreach (var shape in snapshot)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var visual = new DrawingVisual { Opacity = shape.Style.Opacity };
                    RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
                    using (var context = visual.RenderOpen()) { ShapeRenderer.Draw(context, shape, capture.Scale); }
                    root.Children.Add(visual);
                }
                var rendered = new RenderTargetBitmap(capture.Width, capture.Height, 96 * capture.Scale, 96 * capture.Scale, PixelFormats.Pbgra32);
                rendered.Render(root);
                cancellationToken.ThrowIfCancellationRequested();
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(rendered));
                using var stream = new MemoryStream();
                encoder.Save(stream);
                cancellationToken.ThrowIfCancellationRequested();
                completion.TrySetResult(stream.ToArray());
            }
            catch (OperationCanceledException) { completion.TrySetCanceled(cancellationToken); }
            catch (Exception exception) { completion.TrySetException(exception); }
        }) { IsBackground = true, Name = "Drona PNG compositor" };
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
        return completion.Task;
    }
}