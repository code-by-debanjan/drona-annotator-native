namespace Drona.Wpf.Settings;

// Wraps the standard Windows color dialog; always returns a #RRGGBB value (never a named color).
public static class NativeColorPicker
{
    public static string? Pick(string? initialHex)
    {
        using var dialog = new System.Windows.Forms.ColorDialog
        {
            AllowFullOpen = true,
            AnyColor = true,
            FullOpen = true,
            SolidColorOnly = false,
        };

        try { dialog.Color = System.Drawing.ColorTranslator.FromHtml(initialHex ?? "#FFFFFF"); }
        catch (Exception exception) when (exception is ArgumentException or FormatException) { dialog.Color = System.Drawing.Color.White; }

        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) { return null; }
        var color = dialog.Color;
        return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }
}
