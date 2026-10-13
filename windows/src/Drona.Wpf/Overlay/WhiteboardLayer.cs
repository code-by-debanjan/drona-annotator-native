using System.Windows.Controls;
using System.Windows.Media;
using Drona.Core.Domain.Style;

namespace Drona.Wpf.Overlay;

// Spec 3.15: the opaque board surface, exactly covering the display's overlay beneath the marks.
public sealed class WhiteboardLayer : Border
{
    public WhiteboardLayer()
    {
        IsHitTestVisible = false;
        Visibility = System.Windows.Visibility.Collapsed;
    }

    public void SetColor(string hex)
    {
        var normalized = CustomColor.Parse(hex) ?? "#FFFFFF";
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(normalized));
        brush.Freeze();
        Background = brush;
    }
}
