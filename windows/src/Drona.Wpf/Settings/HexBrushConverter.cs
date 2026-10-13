using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Drona.Core.Domain.Style;

namespace Drona.Wpf.Settings;

// "#RRGGBB" text to a solid brush (used for the board color swatches).
public sealed class HexBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var hex = CustomColor.Parse(value as string) ?? "#FFFFFF";
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}
