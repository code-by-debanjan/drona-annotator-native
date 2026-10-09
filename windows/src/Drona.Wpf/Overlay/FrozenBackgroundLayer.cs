using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;

namespace Drona.Wpf.Overlay;

public interface IFrozenBackgroundTarget
{
    DisplayInfo Display { get; }
    void SetBackgroundPending(bool pending);
    void SetFrozenBackground(BitmapSource? image);
}

public sealed class FrozenBackgroundLayer : Image
{
    public FrozenBackgroundLayer()
    {
        IsHitTestVisible = false;
        Stretch = Stretch.Fill;
        SnapsToDevicePixels = true;
    }

    public static BitmapSource CreateBitmap(CapturedImage image)
    {
        image.Validate();
        var bitmap = BitmapSource.Create(image.Width, image.Height, 96 * image.Scale, 96 * image.Scale,
            PixelFormats.Bgra32, null, image.Bgra, image.Stride);
        bitmap.Freeze();
        return bitmap;
    }
}