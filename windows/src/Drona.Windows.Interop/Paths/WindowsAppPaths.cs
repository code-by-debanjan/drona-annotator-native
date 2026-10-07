using Drona.Core.Abstractions;

namespace Drona.Windows.Interop.Paths;

// Spec 5.4.9: %AppData%\DronaAnnotator for settings/logs, Pictures\Drona for exports.
public sealed class WindowsAppPaths : IAppPaths
{
    private const string AppFolderName = "DronaAnnotator";

    public WindowsAppPaths()
    {
        AppDataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppFolderName);
        SettingsFilePath = Path.Combine(AppDataDirectory, "settings.json");
        LogsDirectory = Path.Combine(AppDataDirectory, "logs");
        ExportsDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Drona");
    }

    public string AppDataDirectory { get; }
    public string SettingsFilePath { get; }
    public string LogsDirectory { get; }
    public string ExportsDirectory { get; }
}
