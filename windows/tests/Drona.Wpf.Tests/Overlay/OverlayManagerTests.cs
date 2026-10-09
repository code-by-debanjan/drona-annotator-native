using Drona.Core.Abstractions;
using Drona.Core.Domain.Displays;
using Drona.Core.Application;
using Drona.Wpf.Composition;
using System.Windows.Threading;
using Drona.Wpf.Overlay;
using Xunit;

namespace Drona.Wpf.Tests.Overlay;

public class OverlayManagerTests
{
    private sealed class FakeOverlayWindow : IOverlayWindow
    {
        private static int _nextHandle = 1;

        public FakeOverlayWindow() => Hwnd = _nextHandle++;

        public nint Hwnd { get; }

        public int ShowCount { get; private set; }

        public int CloseCount { get; private set; }

        public DisplayInfo? LastDisplay { get; private set; }

        public List<bool> ClickThroughCalls { get; } = [];

        public List<bool> AnnotationsVisibleCalls { get; } = [];

        public void Show() => ShowCount++;

        public void Close() => CloseCount++;

        public void UpdateDisplay(DisplayInfo display) => LastDisplay = display;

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

    private sealed class FakeWindowController : IWindowController
    {
        public List<nint> Configured { get; } = [];

        public List<nint> BroughtToFront { get; } = [];

        public void Configure(nint hwnd, OverlayLayer layer) => Configured.Add(hwnd);

        public void SetBounds(nint hwnd, DisplayInfo display)
        {
        }

        public void SetClickThrough(nint hwnd, bool enabled)
        {
        }

        public void SetActivatable(nint hwnd, bool activatable)
        {
        }

        public void BringToFront(nint hwnd, OverlayLayer layer) => BroughtToFront.Add(hwnd);

        public IDisposable ExcludeFromCapture(nint hwnd) => new NoopDisposable();

        public nint GetForegroundWindow() => nint.Zero;

        public void RestoreForegroundWindow(nint hwnd)
        {
        }

        private sealed class NoopDisposable : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }

    private static DisplayInfo MakeDisplay(string id, int x, bool primary = false) =>
        new(id, id, new PixelRect(x, 0, 1920, 1080), 1.0, primary);

    private sealed class DisplayService : IDisplayService
    {
        public IReadOnlyList<DisplayInfo> Displays { get; set; } = [];
        public IReadOnlyList<DisplayInfo> GetDisplays() => Displays;
        public event EventHandler? DisplaysChanged;
        public void RaiseChanged() => DisplaysChanged?.Invoke(this, EventArgs.Empty);
    }

    [WpfTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Display_notifications_are_coalesced_on_UI_deferred_during_drag_and_reapply_current_mode(bool drawing)
    {
        var service = new DisplayService { Displays = [MakeDisplay("A", 0, true)] };
        var factory = new FakeOverlayWindowFactory();
        var manager = new OverlayManager(factory, new FakeWindowController());
        var mode = new ModeController(new ModeEffects { OverlayManager = manager });
        if (drawing) { mode.Handle(ModeEvent.ShowToolbar); }
        var dragging = true;
        var reconciliations = 0;
        var dispatcher = Dispatcher.CurrentDispatcher;
        var coordinator = new DisplayChangeCoordinator(dispatcher, service, () => dragging, displays =>
        {
            Assert.True(dispatcher.CheckAccess());
            manager.Reconcile(displays);
            mode.Reapply();
            reconciliations++;
        });
        using (coordinator)
        {
            await Task.Run(() => { service.RaiseChanged(); service.RaiseChanged(); });
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Empty(manager.Windows);
            service.Displays = [MakeDisplay("A", 0, true), MakeDisplay("B", 1920)];
            dragging = false;
            coordinator.RequestReconcile();
            coordinator.RequestReconcile();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal(1, reconciliations);
            Assert.Equal(2, manager.Windows.Count);
            Assert.All(factory.Created, window => Assert.Equal(!drawing, window.ClickThroughCalls.Last()));
            service.Displays = [MakeDisplay("A", 0, true) with { Name = "Renamed", Bounds = new PixelRect(0, 0, 1280, 720) }];
            service.RaiseChanged();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Single(manager.Windows);
            Assert.Equal("Renamed", factory.Created[0].LastDisplay!.Name);
            Assert.Equal(1280, factory.Created[0].LastDisplay!.Bounds.Width);
            Assert.Equal(1, factory.Created[1].CloseCount);
            coordinator.RequestReconcile();
        }
        service.RaiseChanged();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Assert.Equal(2, reconciliations);
    }

    // contract: C-DISP-1
    [Fact]
    public void Reconcile_creates_one_window_per_display()
    {
        var factory = new FakeOverlayWindowFactory();
        var manager = new OverlayManager(factory, new FakeWindowController());

        manager.Reconcile([MakeDisplay("A", 0), MakeDisplay("B", 1920)]);

        Assert.Equal(2, manager.Windows.Count);
        Assert.All(factory.Created, w => Assert.Equal(1, w.ShowCount));
    }

    [Fact]
    public void Reconcile_is_a_no_op_for_a_display_already_present()
    {
        var factory = new FakeOverlayWindowFactory();
        var manager = new OverlayManager(factory, new FakeWindowController());
        manager.Reconcile([MakeDisplay("A", 0)]);

        manager.Reconcile([MakeDisplay("A", 0)]);

        Assert.Single(manager.Windows);
        Assert.Single(factory.Created);
        Assert.Equal(1, factory.Created[0].ShowCount); // never shown twice
    }

    [Fact]
    public void Reconcile_closes_windows_for_removed_displays_but_keeps_others()
    {
        var factory = new FakeOverlayWindowFactory();
        var manager = new OverlayManager(factory, new FakeWindowController());
        manager.Reconcile([MakeDisplay("A", 0), MakeDisplay("B", 1920)]);
        var windowB = factory.Created[1];

        manager.Reconcile([MakeDisplay("A", 0)]);

        Assert.Single(manager.Windows);
        Assert.True(manager.Windows.ContainsKey("A"));
        Assert.Equal(1, windowB.CloseCount);
        Assert.Equal(0, ((FakeOverlayWindow)manager.Windows["A"]).CloseCount);
    }

    [Fact]
    public void Reconcile_adds_a_newly_connected_display_without_touching_existing_ones()
    {
        var factory = new FakeOverlayWindowFactory();
        var manager = new OverlayManager(factory, new FakeWindowController());
        manager.Reconcile([MakeDisplay("A", 0)]);

        manager.Reconcile([MakeDisplay("A", 0), MakeDisplay("B", 1920)]);

        Assert.Equal(2, manager.Windows.Count);
        Assert.Equal(0, factory.Created[0].CloseCount);
    }

    [Fact]
    public void Reconcile_updates_bounds_when_a_displays_geometry_changes()
    {
        var factory = new FakeOverlayWindowFactory();
        var manager = new OverlayManager(factory, new FakeWindowController());
        manager.Reconcile([MakeDisplay("A", 0)]);

        var moved = MakeDisplay("A", 100);
        manager.Reconcile([moved]);

        var window = (FakeOverlayWindow)manager.Windows["A"];
        Assert.Equal(moved, window.LastDisplay);
    }

    // contract: C-DISP-5
    [Fact]
    public void Reconcile_brings_every_overlay_to_front()
    {
        var factory = new FakeOverlayWindowFactory();
        var controller = new FakeWindowController();
        var manager = new OverlayManager(factory, controller);

        manager.Reconcile([MakeDisplay("A", 0), MakeDisplay("B", 1920)]);

        Assert.Equal(2, controller.BroughtToFront.Count);
    }
}
