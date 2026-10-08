using System.IO;
using System.Linq;
using System.Text.Json;
using Drona.Core.Domain.Input;
using Drona.Wpf.Composition;
using Xunit;

namespace Drona.Wpf.Tests.Composition;

// Roadmap Scenario 13 (KEY-1): the real Windows reserved-combo list, checked against the shared
// validation vector's "windows" cases and the rest of Spec 3.6's reserved list.
public class WindowsReservedShortcutsTests
{
    private static string VectorPath(string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "shared", "test-vectors")))
        {
            dir = dir.Parent;
        }

        return Path.Combine(dir!.FullName, "shared", "test-vectors", file);
    }

    // contract: C-KEY-3
    [Fact]
    public void Matches_the_shared_windows_reserved_vector()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(VectorPath("shortcuts.json")));
        var reservedCases = document.RootElement.GetProperty("validation").EnumerateArray()
            .Where(c => c.GetProperty("os").GetString() == "windows" && c.GetProperty("expect").GetString() == "Reserved");

        foreach (var testCase in reservedCases)
        {
            var combo = KeyCombo.Parse(testCase.GetProperty("combo").GetString()!);
            Assert.True(WindowsReservedShortcuts.IsReserved(combo), $"Expected {combo} to be reserved.");
        }
    }

    [Theory]
    [InlineData("Alt+F4")]
    [InlineData("Alt+Tab")]
    [InlineData("Ctrl+Alt+Del")]
    [InlineData("Win+L")]
    public void Rejects_the_spec_3_6_reserved_combos(string text)
    {
        Assert.True(WindowsReservedShortcuts.IsReserved(KeyCombo.Parse(text)));
    }

    [Fact]
    public void Does_not_reserve_ordinary_combos()
    {
        Assert.False(WindowsReservedShortcuts.IsReserved(KeyCombo.Parse("Ctrl+Z")));
        Assert.False(WindowsReservedShortcuts.IsReserved(KeyCombo.Parse("A")));
    }
}
