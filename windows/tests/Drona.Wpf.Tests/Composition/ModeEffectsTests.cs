using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Input;
using Drona.Wpf.Composition;
using Drona.Wpf.Overlay;
using Drona.Wpf.Toolbar;
using Xunit;
using CoreStyle = Drona.Core.Domain.Style.Style;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf.Tests.Composition;

// Roadmap Scenario 12 (OVL-2): ModeEffects is the real wiring between ModeController's state
// machine and the overlay/toolbar windows - click-through on every monitor together, and toolbar
// show/hide. Roadmap Scenario 14 (KEY-2): SetHotkeyScopeActive delegates to the real IHotkeyService.
public class ModeEffectsTests
{
    private sealed class FakeHotkeyService : IHotkeyService
    {
        public List<(HotkeyScope Scope, bool Active)> ScopeCalls { get; } = [];

        public event EventHandler<AppAction>? Pressed;

        public HotkeyResult Register(AppAction action, KeyCombo combo, HotkeyScope scope) => HotkeyResult.Ok;

        public void Unregister(AppAction action)
        {
        }

        public void SetScopeActive(HotkeyScope scope, bool active) => ScopeCalls.Add((scope, active));

        public void SuspendAll()
        {
        }

        public void ResumeAll()
        {
        }

        // Never invoked by these tests; keeps the compiler happy about the unused event.
        public void RaisePressed(AppAction action) => Pressed?.Invoke(this, action);
    }

    private sealed class FakeOverlayWindow : IOverlayWindow
    {
        private static int _nextHandle = 1;

        public FakeOverlayWindow() => Hwnd = _nextHandle++;

        public nint Hwnd { get; }

        public List<bool> ClickThroughCalls { get; } = [];

        public List<bool> AnnotationsVisibleCalls { get; } = [];

        public void Show()
        {
        }

        public void Close()
        {
        }

        public void UpdateDisplay(DisplayInfo display)
        {
        }

        public void SetClickThrough(bool enabled) => ClickThroughCalls.Add(enabled);

        public void SetAnnotationsVisible(bool visible) => AnnotationsVisibleCalls.Add(visible);
    }

    private sealed class FakeOverlayWindowFactory : IOverlayWindowFactory
    {
        public List<FakeOverlayWindow> Created { get; } = [];

        public IOverlayWindow Create(DisplayInfo display)
        {
            var window = new FakeOverlayWindow();
            Created.Add(window);
            return window;
        }
    }

    private sealed class NoopWindowController : IWindowController
    {
        public void Configure(nint hwnd, OverlayLayer layer)
        {
        }

        public void SetBounds(nint hwnd, DisplayInfo display)
        {
        }

        public void SetClickThrough(nint hwnd, bool enabled)
        {
        }

        public void SetActivatable(nint hwnd, bool activatable)
        {
        }

        public void BringToFront(nint hwnd, OverlayLayer layer)
        {
        }

        public IDisposable ExcludeFromCapture(nint hwnd) => throw new NotSupportedException();

        public nint GetForegroundWindow() => nint.Zero;

        public void RestoreForegroundWindow(nint hwnd)
        {
        }
    }

    private static DisplayInfo MakeDisplay(string id, int x) =>
        new(id, id, new PixelRect(x, 0, 1920, 1080), 1.0, x == 0);

    // contract: C-MODE-2
    [Fact]
    public void SetOverlaysClickThrough_toggles_every_overlay_window_together()
    {
        var factory = new FakeOverlayWindowFactory();
        var manager = new OverlayManager(factory, new NoopWindowController());
        manager.Reconcile([MakeDisplay("A", 0), MakeDisplay("B", 1920)]);
        var effects = new ModeEffects { OverlayManager = manager };

        effects.SetOverlaysClickThrough(true);

        Assert.Equal(2, factory.Created.Count);
        Assert.All(factory.Created, window => Assert.Equal([true], window.ClickThroughCalls));

        effects.SetOverlaysClickThrough(false);

        Assert.All(factory.Created, window => Assert.Equal([true, false], window.ClickThroughCalls));
    }

    // "Hide annotations" means the marks disappear, not just that clicks pass through.
    [Fact]
    public void SetOverlaysClickThrough_hides_and_shows_the_drawn_marks_together_with_click_through()
    {
        var factory = new FakeOverlayWindowFactory();
        var manager = new OverlayManager(factory, new NoopWindowController());
        manager.Reconcile([MakeDisplay("A", 0), MakeDisplay("B", 1920)]);
        var effects = new ModeEffects { OverlayManager = manager };

        effects.SetOverlaysClickThrough(true);

        Assert.All(factory.Created, window => Assert.Equal([false], window.AnnotationsVisibleCalls));

        effects.SetOverlaysClickThrough(false);

        Assert.All(factory.Created, window => Assert.Equal([false, true], window.AnnotationsVisibleCalls));
    }

    [Fact]
    public void SetOverlaysClickThrough_is_a_noop_before_the_overlay_manager_is_assigned()
    {
        var effects = new ModeEffects();

        effects.SetOverlaysClickThrough(true); // must not throw
    }

    private static ToolbarViewModel MakeToolbarViewModel() =>
        new(new ToolController(CoreStyle.Create(Swatches.All[0], 1.0, 4, 24)), new UndoCoordinator(), new DisplayCanvasStore(),
            new ModeController(new ModeEffects()));

    private sealed class FakeDisplayService(DisplayInfo display) : IDisplayService
    {
        public IReadOnlyList<DisplayInfo> GetDisplays() => [display];

        public event EventHandler? DisplaysChanged { add { } remove { } }
    }

    // contract: C-MODE-2
    [WpfFact]
    public void SetToolbarVisible_shows_and_hides_the_real_toolbar_window()
    {
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1.0, true);
        var toolbarWindow = new ToolbarWindow(
            MakeToolbarViewModel(), new NoopWindowController(), display,
            new ToolbarGate(), new ToolOptionsController(new ToolbarGate()), new ToolStyleStore(), new FakeDisplayService(display));
        toolbarWindow.Show();
        var effects = new ModeEffects { ToolbarWindow = toolbarWindow };

        effects.SetToolbarVisible(false);
        Assert.Equal(System.Windows.Visibility.Hidden, toolbarWindow.Visibility);

        effects.SetToolbarVisible(true);
        Assert.Equal(System.Windows.Visibility.Visible, toolbarWindow.Visibility);

        toolbarWindow.Close();
    }

    [Fact]
    public void SetToolbarVisible_is_a_noop_before_the_toolbar_window_is_assigned()
    {
        var effects = new ModeEffects();

        effects.SetToolbarVisible(true); // must not throw
    }

    private sealed class Log : IDiagnosticLog
    {
        public void Info(string category, string message) { }
        public void Warn(string category, string message) { }
        public void Error(string category, string message, Exception? exception = null) { }
    }

    [WpfTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancelling_pending_capture_restores_the_requested_toolbar_visibility(bool toggleOff)
    {
        var display = MakeDisplay("primary", 0);
        var toolbarWindow = new ToolbarWindow(MakeToolbarViewModel(), new NoopWindowController(), display,
            new ToolbarGate(), new ToolOptionsController(new ToolbarGate()), new ToolStyleStore(), new FakeDisplayService(display));
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var frozen = new FrozenBackgroundService(System.Windows.Threading.Dispatcher.CurrentDispatcher,
            () => [], (_, _, _) => pending.Task, new Log());
        var effects = new ModeEffects { ToolbarWindow = toolbarWindow, FrozenBackgroundService = frozen };
        try
        {
            effects.SetToolbarVisible(true);
            effects.BeginFrozenBackgroundCapture();
            Assert.True(frozen.IsCapturing);
            Assert.Equal(System.Windows.Visibility.Hidden, toolbarWindow.Visibility);
            if (toggleOff) { effects.FrozenBackgroundEnabled = false; }
            else { effects.ReleaseFrozenBackground(); }
            Assert.False(frozen.IsCapturing);
            Assert.Equal(System.Windows.Visibility.Visible, toolbarWindow.Visibility);
            pending.SetResult();
            await frozen.CaptureTask;
        }
        finally { toolbarWindow.Close(); }
    }

    // contract: C-MODE-2
    [Fact]
    public void SetHotkeyScopeActive_delegates_to_the_real_hotkey_service()
    {
        var hotkeys = new FakeHotkeyService();
        var effects = new ModeEffects { HotkeyService = hotkeys };

        effects.SetHotkeyScopeActive(HotkeyScope.Drawing, true);

        Assert.Equal([(HotkeyScope.Drawing, true)], hotkeys.ScopeCalls);
    }

    [Fact]
    public void SetHotkeyScopeActive_is_a_noop_before_the_hotkey_service_is_assigned()
    {
        var effects = new ModeEffects();

        effects.SetHotkeyScopeActive(HotkeyScope.Drawing, true); // must not throw
    }
}
