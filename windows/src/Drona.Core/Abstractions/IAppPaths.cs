namespace Drona.Core.Abstractions;

// Spec 3.11 / 3.13 / 3.9 paths. Resolved per-OS by the Interop project.
public interface IAppPaths
{
    string AppDataDirectory { get; }
    string SettingsFilePath { get; }
    string LogsDirectory { get; }
    string ExportsDirectory { get; }
}
