using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Drona.Core.Abstractions;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;
using Drona.Wpf.Composition;
using Drona.Wpf.Overlay;
using Xunit;

namespace Drona.Wpf.Tests.Composition;

// Roadmap Scenario 35: the live mirror service and how ModeEffects chooses between it, the freeze and nothing.
public class LiveBackgroundServiceTests
{
    private sealed class Target(string id) : IFrozenBackgroundTarget
    {
        public DisplayInfo Display { get; set; } = new(id, id, new PixelRect(0, 0, 4, 2), 1, true);
        public bool Pending { get; private set; }
        public BitmapSource? Image { get; private set; }
        public void SetBackgroundPending(bool pending) => Pending = pending;
        public void SetFrozenBackground(BitmapSource? image) => Image = image;
    }

    private sealed class WindowTarget : Window, IFrozenBackgroundTarget
    {
        public DisplayInfo Display { get; } = new("w", "w", new PixelRect(0, 0, 4, 2), 1, true);
        public void SetBackgroundPending(bool pending) { }
        public void SetFrozenBackground(BitmapSource? image) { }
    }

    private sealed class Log : IDiagnosticLog
    {
        public int Errors { get; private set; }
        public void Info(string category, string message) { }
        public void Warn(string category, string message) { }
        public void Error(string category, string message, Exception? exception = null) => Errors++;
    }

    private sealed class FakeSource : ILiveBackgroundSource
    {
        public int Starts { get; private set; }
        public int Stops { get; private set; }
        public Exception? StartError { get; init; }
        public event EventHandler<LiveFrame>? FrameReady;
        public event Action<Exception>? Failed;
        public Task StartAsync(DisplayInfo display, CancellationToken cancellationToken)
        {
            Starts++;
            return StartError is null ? Task.CompletedTask : Task.FromException(StartError);
        }
        public void Stop() => Stops++;
        // The real source raises frames from its own thread, so tests do the same.
        public Task Raise(LiveFrame frame) => Task.Run(() => FrameReady?.Invoke(this, frame));
        public void Fail(Exception exception) => Failed?.Invoke(exception);
    }

    private sealed class Exclusions
    {
        public List<nint> Applied { get; } = [];
        public int Released { get; private set; }
        public HashSet<nint> Refused { get; } = [];
        public IDisposable? Apply(nint handle)
        {
            if (Refused.Contains(handle)) { return null; }
            Applied.Add(handle);
            return new Scope(this);
        }
        private sealed class Scope(Exclusions owner) : IDisposable
        {
            private bool _disposed;
            public void Dispose()
            {
                if (_disposed) { return; }
                _disposed = true;
                owner.Released++;
            }
        }
    }

    private sealed class Rig : IDisposable
    {
        public Rig(Exception? startError = null)
        {
            Targets = [new Target("A")];
            Handles = [101, 102];
            Service = new LiveBackgroundService(Dispatcher.CurrentDispatcher, () => Targets,
                () =>
                {
                    var source = new FakeSource { StartError = startError };
                    Sources.Add(source);
                    return source;
                }, () => Handles, new Log(), Exclusions.Apply, TimeSpan.FromMilliseconds(20));
        }

        public List<IFrozenBackgroundTarget> Targets { get; }
        public List<nint> Handles { get; }
        public List<FakeSource> Sources { get; } = [];
        public Exclusions Exclusions { get; } = new();
        public LiveBackgroundService Service { get; }
        public Target First => (Target)Targets[0];
        public void Dispose() => Service.Dispose();
    }

    private static LiveFrame Frame(byte fill, PixelRect? changed = null, byte[]? pixels = null)
    {
        pixels ??= Enumerable.Range(0, 32).Select(index => index % 4 == 3 ? (byte)255 : fill).ToArray();
        return new LiveFrame(4, 2, 16, pixels, changed ?? new PixelRect(0, 0, 4, 2));
    }

    private static byte[] Pixel(BitmapSource bitmap, int x, int y)
    {
        var pixel = new byte[4];
        bitmap.CopyPixels(new Int32Rect(x, y, 1, 1), pixel, 4, 0);
        return pixel;
    }

    private static async Task YieldAsync() => await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

    // contract: C-LIVE-2
    [WpfFact]
    public async Task The_first_frame_is_shown_and_releases_the_input_gate_then_only_the_changed_rectangle_is_copied()
    {
        using var rig = new Rig();
        rig.Service.Begin();
        var source = Assert.Single(rig.Sources);
        Assert.True(rig.First.Pending);
        Assert.Null(rig.First.Image);

        await source.Raise(Frame(10));

        Assert.False(rig.First.Pending);
        Assert.Equal(10, Pixel(rig.First.Image!, 0, 0)[0]);

        var next = Frame(10).Pixels.ToArray();
        next[0] = 77;
        next[(1 * 16) + (3 * 4)] = 99;
        await source.Raise(Frame(10, new PixelRect(3, 1, 1, 1), next));

        Assert.Equal(10, Pixel(rig.First.Image!, 0, 0)[0]);
        Assert.Equal(99, Pixel(rig.First.Image!, 3, 1)[0]);
        Assert.True(rig.Service.IsRunning);
    }

    // contract: C-LIVE-2
    [WpfFact]
    public async Task Leaving_drawing_stops_the_source_clears_the_picture_and_restores_every_window()
    {
        using var rig = new Rig();
        rig.Service.Begin();
        await rig.Sources[0].Raise(Frame(10));
        Assert.Equal([101, 102], rig.Exclusions.Applied);

        rig.Service.End();

        Assert.Equal(1, rig.Sources[0].Stops);
        Assert.Null(rig.First.Image);
        Assert.False(rig.First.Pending);
        Assert.False(rig.Service.IsRunning);
        Assert.Equal(2, rig.Exclusions.Released);
    }

    // contract: C-LIVE-2
    [WpfFact]
    public async Task A_window_that_opens_during_the_feed_is_excluded_by_the_periodic_sweep()
    {
        using var rig = new Rig();
        rig.Service.Begin();

        rig.Handles.Add(103);
        for (var attempt = 0; attempt < 100 && !rig.Exclusions.Applied.Contains(103); attempt++) { await Task.Delay(20); }

        Assert.Contains((nint)103, rig.Exclusions.Applied);
        Assert.Single(rig.Exclusions.Applied, handle => handle == 103);
    }

    // contract: C-LIVE-2
    [WpfFact]
    public void An_overlay_that_cannot_be_hidden_from_capture_stops_the_feed_instead_of_mirroring_itself()
    {
        var window = new WindowTarget();
        var handle = new WindowInteropHelper(window).EnsureHandle();
        var exclusions = new Exclusions();
        exclusions.Refused.Add(handle);
        var unavailable = new List<string>();
        using var service = new LiveBackgroundService(Dispatcher.CurrentDispatcher, () => [window], () => new FakeSource(), () => [handle], new Log(), exclusions.Apply);
        service.Unavailable += unavailable.Add;
        try
        {
            service.Begin();

            Assert.False(service.IsAvailable);
            Assert.False(service.IsRunning);
            Assert.Single(unavailable);
        }
        finally { window.Close(); }
    }

    // contract: C-LIVE-3
    [WpfFact]
    public async Task A_failure_while_running_clears_the_picture_reports_once_and_stops_retrying()
    {
        using var rig = new Rig();
        var unavailable = new List<string>();
        rig.Service.Unavailable += unavailable.Add;
        rig.Service.Begin();
        await rig.Sources[0].Raise(Frame(10));

        rig.Sources[0].Fail(new InvalidOperationException("lost"));
        await YieldAsync();
        rig.Sources[0].Fail(new InvalidOperationException("lost again"));
        await YieldAsync();

        Assert.Single(unavailable);
        Assert.False(rig.Service.IsAvailable);
        Assert.False(rig.Service.IsRunning);
        Assert.Null(rig.First.Image);
        Assert.False(rig.First.Pending);
        Assert.Equal(2, rig.Exclusions.Released);

        rig.Service.Begin();
        Assert.Single(rig.Sources);

        rig.Service.ResetAvailability();
        rig.Service.Begin();
        Assert.Equal(2, rig.Sources.Count);
    }

    // contract: C-LIVE-3
    [WpfFact]
    public async Task A_source_that_cannot_start_is_reported_and_never_leaves_the_input_gate_closed()
    {
        using var rig = new Rig(startError: new InvalidOperationException("output busy"));
        var unavailable = new List<string>();
        rig.Service.Unavailable += unavailable.Add;

        rig.Service.Begin();
        await YieldAsync();

        Assert.Single(unavailable);
        Assert.False(rig.First.Pending);
        Assert.False(rig.Service.IsAvailable);
    }

    // contract: C-LIVE-2
    [WpfFact]
    public async Task A_whiteboard_on_a_display_stops_its_feed_and_closing_it_starts_the_feed_again()
    {
        using var rig = new Rig();
        var first = rig.First;
        var second = new Target("B");
        rig.Targets.Add(second);
        rig.Service.Begin();
        Assert.Equal(2, rig.Sources.Count);
        await rig.Sources[0].Raise(Frame(10));
        await rig.Sources[1].Raise(Frame(20));

        rig.Targets.Remove(first);
        rig.Service.TargetsChanged();

        Assert.Equal(1, rig.Sources[0].Stops);
        Assert.Equal(0, rig.Sources[1].Stops);
        Assert.NotNull(second.Image);
        Assert.Null(first.Image);

        rig.Targets.Insert(0, first);
        rig.Service.TargetsChanged();

        Assert.Equal(3, rig.Sources.Count);
        Assert.Equal(1, rig.Sources[1].Starts);
    }

    [WpfFact]
    public async Task Frames_arriving_after_the_feed_was_stopped_are_ignored()
    {
        using var rig = new Rig();
        rig.Service.Begin();
        var source = rig.Sources[0];
        rig.Service.End();

        await source.Raise(Frame(10));

        Assert.Null(rig.First.Image);
    }

    // contract: C-LIVE-1, C-LIVE-3
    [WpfFact]
    public async Task Mode_effects_prefer_live_over_freeze_and_fall_back_to_the_freeze_when_live_fails()
    {
        var target = new Target("A");
        var captures = 0;
        using var frozen = new FrozenBackgroundService(Dispatcher.CurrentDispatcher, () => [target],
            (displays, completed, token) => { captures++; return Task.CompletedTask; }, new Log());
        var sources = new List<FakeSource>();
        var exclusions = new Exclusions();
        using var live = new LiveBackgroundService(Dispatcher.CurrentDispatcher, () => [target],
            () => { var source = new FakeSource(); sources.Add(source); return source; }, () => [1], new Log(), exclusions.Apply);
        var effects = new ModeEffects { FrozenBackgroundService = frozen, LiveBackgroundService = live, FrozenBackgroundEnabled = true };

        effects.BeginFrozenBackgroundCapture();
        Assert.Equal(1, captures);
        effects.ReleaseFrozenBackground();

        effects.LiveBackgroundEnabled = true;
        effects.BeginFrozenBackgroundCapture();
        Assert.Equal(1, captures);
        Assert.Single(sources);
        Assert.True(live.IsRunning);

        sources[0].Fail(new InvalidOperationException("lost"));
        await YieldAsync();

        Assert.Equal(2, captures);
        Assert.False(live.IsRunning);
        Assert.False(live.IsAvailable);

        effects.ReleaseFrozenBackground();
    }

    // contract: C-LIVE-1
    [WpfFact]
    public void Turning_live_off_while_drawing_returns_to_the_freeze_and_leaving_drawing_stops_the_feed()
    {
        var target = new Target("A");
        var captures = 0;
        using var frozen = new FrozenBackgroundService(Dispatcher.CurrentDispatcher, () => [target],
            (displays, completed, token) => { captures++; return Task.CompletedTask; }, new Log());
        var sources = new List<FakeSource>();
        using var live = new LiveBackgroundService(Dispatcher.CurrentDispatcher, () => [target],
            () => { var source = new FakeSource(); sources.Add(source); return source; }, () => [1], new Log(), new Exclusions().Apply);
        var effects = new ModeEffects { FrozenBackgroundService = frozen, LiveBackgroundService = live, FrozenBackgroundEnabled = true, LiveBackgroundEnabled = true };

        effects.BeginFrozenBackgroundCapture();
        Assert.Equal(0, captures);
        Assert.True(live.IsRunning);

        effects.LiveBackgroundEnabled = false;
        Assert.Equal(1, captures);
        Assert.False(live.IsRunning);
        Assert.Equal(1, sources[0].Stops);

        effects.LiveBackgroundEnabled = true;
        Assert.True(live.IsRunning);
        effects.ReleaseFrozenBackground();
        Assert.False(live.IsRunning);
    }

    // contract: C-LIVE-3
    [WpfFact]
    public async Task Without_a_freeze_a_failed_live_view_leaves_a_transparent_overlay_and_drawing_keeps_working()
    {
        var target = new Target("A");
        var captures = 0;
        using var frozen = new FrozenBackgroundService(Dispatcher.CurrentDispatcher, () => [target],
            (displays, completed, token) => { captures++; return Task.CompletedTask; }, new Log());
        var sources = new List<FakeSource>();
        using var live = new LiveBackgroundService(Dispatcher.CurrentDispatcher, () => [target],
            () => { var source = new FakeSource { StartError = new InvalidOperationException("busy") }; sources.Add(source); return source; }, () => [1], new Log(), new Exclusions().Apply);
        var effects = new ModeEffects { FrozenBackgroundService = frozen, LiveBackgroundService = live, FrozenBackgroundEnabled = false, LiveBackgroundEnabled = true };

        effects.BeginFrozenBackgroundCapture();
        await YieldAsync();

        Assert.Equal(0, captures);
        Assert.False(target.Pending);
        Assert.Null(target.Image);
        Assert.False(live.IsAvailable);
    }
}
