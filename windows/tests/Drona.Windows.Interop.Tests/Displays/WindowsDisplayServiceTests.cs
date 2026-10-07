using Drona.Windows.Interop.Displays;
using Drona.Windows.Interop.Native;
using Xunit;

namespace Drona.Windows.Interop.Tests.Displays;

public class WindowsDisplayServiceTests
{
    private sealed class FakeNativeApi : IDisplayNativeApi
    {
        public IReadOnlyList<RawMonitor> Monitors { get; set; } = [];

        public IReadOnlyList<DisplayPathInfo> Paths { get; set; } = [];

        public IReadOnlyList<RawMonitor> EnumerateMonitors() => Monitors;

        public IReadOnlyList<DisplayPathInfo> QueryDisplayPaths() => Paths;
    }

    private sealed class FakeMessageSource : IWindowMessageSource
    {
        public event Func<int, nint, nint, bool>? Message;

        public void Raise(int msg) => Message?.Invoke(msg, nint.Zero, nint.Zero);
    }

    // contract: C-DISP-4
    [Fact]
    public void Stable_id_survives_a_different_gdi_name_after_replugging()
    {
        var api = new FakeNativeApi
        {
            Monitors = [new RawMonitor(@"\\.\DISPLAY1", new(0, 0, 1920, 1080), 1.0, true)],
            Paths = [new DisplayPathInfo(@"\\.\DISPLAY1", "MONITOR\\ABC123", "Dell U2720Q")],
        };
        using var service = new WindowsDisplayService(api, new FakeMessageSource());
        var firstId = service.GetDisplays()[0].Id;

        // Simulate a reboot/replug: Windows now hands the SAME physical monitor a different GDI
        // device name, but QueryDisplayPaths still resolves the new name to the same stable id.
        api.Monitors = [new RawMonitor(@"\\.\DISPLAY2", new(0, 0, 1920, 1080), 1.0, true)];
        api.Paths = [new DisplayPathInfo(@"\\.\DISPLAY2", "MONITOR\\ABC123", "Dell U2720Q")];
        var secondId = service.GetDisplays()[0].Id;

        Assert.Equal(firstId, secondId);
    }

    // contract: C-DISP-4
    [Fact]
    public void Falls_back_to_display_n_when_the_friendly_name_is_missing()
    {
        var api = new FakeNativeApi
        {
            Monitors = [new RawMonitor(@"\\.\DISPLAY1", new(0, 0, 1920, 1080), 1.0, true)],
            Paths = [new DisplayPathInfo(@"\\.\DISPLAY1", "MONITOR\\ABC123", string.Empty)],
        };
        using var service = new WindowsDisplayService(api, new FakeMessageSource());

        var display = service.GetDisplays()[0];

        Assert.Equal("Display 1", display.Name);
        Assert.Equal("MONITOR\\ABC123", display.Id);
    }

    [Fact]
    public void Falls_back_to_the_gdi_name_and_display_n_when_no_path_matches_at_all()
    {
        var api = new FakeNativeApi
        {
            Monitors = [new RawMonitor(@"\\.\DISPLAY1", new(0, 0, 1920, 1080), 1.0, true)],
            Paths = [],
        };
        using var service = new WindowsDisplayService(api, new FakeMessageSource());

        var display = service.GetDisplays()[0];

        Assert.Equal(@"\\.\DISPLAY1", display.Id);
        Assert.Equal("Display 1", display.Name);
    }

    // contract: C-DISP-4
    [Fact]
    public void The_primary_display_is_listed_first()
    {
        var api = new FakeNativeApi
        {
            Monitors =
            [
                new RawMonitor(@"\\.\DISPLAY1", new(-1920, 0, 1920, 1080), 1.0, false),
                new RawMonitor(@"\\.\DISPLAY2", new(0, 0, 2560, 1440), 1.25, true),
            ],
            Paths = [],
        };
        using var service = new WindowsDisplayService(api, new FakeMessageSource());

        var displays = service.GetDisplays();

        Assert.True(displays[0].IsPrimary);
        Assert.Equal(@"\\.\DISPLAY2", displays[0].Id);
    }

    [Fact]
    public void Bounds_and_scale_pass_through_unchanged()
    {
        var api = new FakeNativeApi
        {
            Monitors = [new RawMonitor(@"\\.\DISPLAY1", new(100, 200, 3840, 2160), 1.5, true)],
            Paths = [],
        };
        using var service = new WindowsDisplayService(api, new FakeMessageSource());

        var display = service.GetDisplays()[0];

        Assert.Equal(new(100, 200, 3840, 2160), display.Bounds);
        Assert.Equal(1.5, display.Scale);
    }

    // contract: C-DISP-2
    [Fact]
    public async Task A_burst_of_messages_raises_exactly_one_DisplaysChanged_after_the_debounce()
    {
        var messageSource = new FakeMessageSource();
        using var service = new WindowsDisplayService(
            new FakeNativeApi(), messageSource, debounceMilliseconds: 30);
        var raisedCount = 0;
        service.DisplaysChanged += (_, _) => raisedCount++;

        for (var i = 0; i < 5; i++)
        {
            messageSource.Raise(0x007E); // WM_DISPLAYCHANGE
            await Task.Delay(5);
        }

        await Task.Delay(100);

        Assert.Equal(1, raisedCount);
    }

    [Fact]
    public async Task Unrelated_messages_do_not_trigger_DisplaysChanged()
    {
        var messageSource = new FakeMessageSource();
        using var service = new WindowsDisplayService(
            new FakeNativeApi(), messageSource, debounceMilliseconds: 20);
        var raised = false;
        service.DisplaysChanged += (_, _) => raised = true;

        messageSource.Raise(0x0001); // some unrelated message

        await Task.Delay(60);

        Assert.False(raised);
    }
}
