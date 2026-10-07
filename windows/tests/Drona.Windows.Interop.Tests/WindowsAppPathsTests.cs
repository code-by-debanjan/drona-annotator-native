using Drona.Windows.Interop.Paths;
using Xunit;

namespace Drona.Windows.Interop.Tests;

public class WindowsAppPathsTests
{
    [Fact]
    public void Paths_are_rooted_under_the_app_folder()
    {
        var paths = new WindowsAppPaths();

        Assert.EndsWith("DronaAnnotator", paths.AppDataDirectory);
        Assert.EndsWith("settings.json", paths.SettingsFilePath);
        Assert.EndsWith("logs", paths.LogsDirectory);
        Assert.EndsWith("Drona", paths.ExportsDirectory);
    }
}
