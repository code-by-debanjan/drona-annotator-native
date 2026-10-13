using Microsoft.Win32;

namespace Drona.Wpf.Composition;

// The OS file dialog for pictures (the only way a file enters the app: no clipboard, no drag and drop).
public static class ImageFilePicker
{
    public static IReadOnlyList<string> Pick(System.Windows.Window? owner = null)
    {
        var supported = string.Join(';', ImageAssetLoader.RasterExtensions.Select(extension => "*" + extension).Append("*.svg"));
        var dialog = new OpenFileDialog
        {
            Title = "Add image",
            Multiselect = true,
            CheckFileExists = true,
            Filter = $"Images ({supported})|{supported}|All files (*.*)|*.*",
        };
        var chosen = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
        return chosen == true ? dialog.FileNames : [];
    }
}
