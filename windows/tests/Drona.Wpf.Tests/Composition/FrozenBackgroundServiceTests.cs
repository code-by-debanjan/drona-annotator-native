using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Style;
using Drona.Wpf.Composition;
using Drona.Wpf.Overlay;
using Drona.Wpf.Rendering;
using Xunit;

namespace Drona.Wpf.Tests.Composition;

public class FrozenBackgroundServiceTests
{
    private sealed class Target(string id, double scale = 1) : IFrozenBackgroundTarget
    {
        public DisplayInfo Display { get; set; } = new(id, id, new PixelRect(0, 0, 2, 1), scale, true);
        public bool Pending { get; private set; }
        public BitmapSource? Image { get; private set; }
        public void SetBackgroundPending(bool pending) => Pending = pending;
        public void SetFrozenBackground(BitmapSource? image) => Image = image;
    }

    private sealed class Log : IDiagnosticLog
    {
        public int Errors { get; private set; }
        public void Info(string category, string message) { }
        public void Warn(string category, string message) { }
        public void Error(string category, string message, Exception? exception = null) => Errors++;
    }

    private sealed class Capture
    {
        public sealed record Request(IReadOnlyList<DisplayInfo> Displays, Action<DisplayInfo, CapturedImage?> Completed,
            CancellationToken Token, TaskCompletionSource Completion);
        public List<Request> Requests { get; } = [];
        public Task Run(IReadOnlyList<DisplayInfo> displays, Action<DisplayInfo, CapturedImage?> completed, CancellationToken token)
        {
            var request = new Request(displays, completed, token, new(TaskCreationOptions.RunContinuationsAsynchronously));
            Requests.Add(request);
            return request.Completion.Task;
        }
    }

    private static CapturedImage Frame(double scale = 1) => new([10, 20, 30, 255, 40, 50, 60, 255], 2, 1, 8, scale);

    [WpfFact]
    public async Task Display_changes_recapture_and_reject_old_geometry_without_recapturing_renames()
    {
        var first = new Target("first");
        var second = new Target("second");
        List<IFrozenBackgroundTarget> targets = [first];
        var capture = new Capture();
        using var service = new FrozenBackgroundService(Dispatcher.CurrentDispatcher, () => targets, capture.Run, new Log());
        service.BeginDrawing();
        var oldTask = service.CaptureTask;
        var old = capture.Requests[0];
        first.Display = first.Display with { Scale = 1.5 };
        service.BeginDrawing();
        Assert.True(old.Token.IsCancellationRequested);
        Assert.True(first.Pending);
        Assert.False(second.Pending);
        old.Completed(old.Displays[0], Frame());
        old.Completion.SetResult();
        await oldTask;
        Assert.Null(first.Image);
        var current = capture.Requests[1];
        Assert.Single(current.Displays);
        current.Completed(first.Display, Frame(1.5));
        current.Completion.SetResult();
        await service.CaptureTask;
        Assert.Equal(144, first.Image!.DpiX);
        first.Display = first.Display with { Name = "Renamed" };
        service.BeginDrawing();
        Assert.Equal(2, capture.Requests.Count);
        first.Display = first.Display with { Bounds = new PixelRect(0, 0, 4, 1) };
        service.BeginDrawing();
        Assert.Equal(4, capture.Requests[2].Displays[0].Bounds.Width);
        capture.Requests[2].Completion.SetResult();
        await service.CaptureTask;
        targets.Add(second);
        service.BeginDrawing();
        Assert.True(second.Pending);
        Assert.Equal(2, capture.Requests[3].Displays.Count);
        capture.Requests[3].Completed(second.Display, Frame());
        capture.Requests[3].Completion.SetResult();
        await service.CaptureTask;
        Assert.NotNull(second.Image);
        targets.Remove(second);
        service.BeginDrawing();
        Assert.Single(capture.Requests[4].Displays);
        capture.Requests[4].Completion.SetResult();
        await service.CaptureTask;
    }

    [WpfFact]
    public async Task Mode_effects_apply_preference_changes_to_the_active_session()
    {
        var target = new Target("first");
        var capture = new Capture();
        using var service = new FrozenBackgroundService(Dispatcher.CurrentDispatcher, () => [target], capture.Run, new Log());
        var effects = new ModeEffects { FrozenBackgroundService = service };
        effects.BeginFrozenBackgroundCapture();
        var request = Assert.Single(capture.Requests);
        request.Completed(target.Display, Frame());
        request.Completion.SetResult();
        await service.CaptureTask;
        Assert.NotNull(target.Image);
        effects.FrozenBackgroundEnabled = false;
        Assert.Null(target.Image);
        effects.FrozenBackgroundEnabled = true;
        Assert.Equal(2, capture.Requests.Count);
        Assert.True(target.Pending);
        effects.ReleaseFrozenBackground();
        capture.Requests[1].Completion.SetResult();
        await service.CaptureTask;
        Assert.Null(target.Image);
        Assert.False(target.Pending);
    }

    // contract: C-FRZ-1
    [WpfFact]
    public async Task Each_display_is_gated_until_its_own_frame_is_ready_and_exit_releases_all_sources()
    {
        var first = new Target("first", 1.5);
        var second = new Target("second");
        var capture = new Capture();
        using var service = new FrozenBackgroundService(Dispatcher.CurrentDispatcher, () => [first, second], capture.Run, new Log());
        var hints = 0;
        service.FrameReady += () => hints++;
        service.BeginDrawing();
        Assert.True(first.Pending);
        Assert.True(second.Pending);
        var request = Assert.Single(capture.Requests);
        await Task.Run(() => request.Completed(first.Display, Frame(1.5)));
        Assert.False(first.Pending);
        Assert.True(second.Pending);
        Assert.True(first.Image!.IsFrozen);
        Assert.Equal(0, hints);
        Assert.Equal(144, first.Image.DpiX);
        Assert.Equal(2 / 1.5, first.Image.Width, 6);
        request.Completed(second.Display, null);
        Assert.False(second.Pending);
        Assert.Null(second.Image);
        request.Completion.SetResult();
        await service.CaptureTask;
        Assert.Equal(1, hints);
        service.EndDrawing();
        Assert.Null(first.Image);
        Assert.Null(second.Image);
    }

    [WpfFact]
    public async Task Exit_and_reentry_ignore_late_results_from_the_previous_session()
    {
        var target = new Target("first");
        var capture = new Capture();
        using var service = new FrozenBackgroundService(Dispatcher.CurrentDispatcher, () => [target], capture.Run, new Log());
        service.BeginDrawing();
        var oldTask = service.CaptureTask;
        var old = capture.Requests[0];
        service.EndDrawing();
        Assert.True(old.Token.IsCancellationRequested);
        Assert.False(target.Pending);
        service.BeginDrawing();
        old.Completed(target.Display, Frame());
        old.Completion.SetResult();
        await oldTask;
        Assert.Null(target.Image);
        Assert.True(target.Pending);
        var current = capture.Requests[1];
        current.Completed(target.Display, Frame());
        current.Completion.SetResult();
        await service.CaptureTask;
        Assert.NotNull(target.Image);
        Assert.False(target.Pending);
    }

    // contract: C-FRZ-4
    [WpfFact]
    public async Task Disabled_setting_skips_capture_and_toggle_off_cancels_and_clears()
    {
        var target = new Target("first");
        var capture = new Capture();
        using var service = new FrozenBackgroundService(Dispatcher.CurrentDispatcher, () => [target], capture.Run, new Log()) { Enabled = false };
        service.BeginDrawing();
        Assert.Empty(capture.Requests);
        service.Enabled = true;
        var request = Assert.Single(capture.Requests);
        request.Completed(target.Display, Frame());
        service.Enabled = false;
        Assert.True(request.Token.IsCancellationRequested);
        Assert.Null(target.Image);
        Assert.False(target.Pending);
        request.Completed(target.Display, Frame());
        request.Completion.SetResult();
        await service.CaptureTask;
        service.Refresh();
        Assert.Single(capture.Requests);
        Assert.Null(target.Image);
    }

    [WpfFact]
    public async Task Refresh_replaces_the_frame_without_reentering_drawing()
    {
        var target = new Target("first");
        var capture = new Capture();
        using var service = new FrozenBackgroundService(Dispatcher.CurrentDispatcher, () => [target], capture.Run, new Log());
        service.BeginDrawing();
        var first = capture.Requests[0];
        first.Completed(target.Display, Frame());
        first.Completion.SetResult();
        await service.CaptureTask;
        var previous = target.Image;
        service.BeginDrawing();
        Assert.Single(capture.Requests);
        service.Refresh();
        Assert.True(target.Pending);
        Assert.Same(previous, target.Image);
        var refreshed = capture.Requests[1];
        refreshed.Completed(target.Display, Frame());
        refreshed.Completion.SetResult();
        await service.CaptureTask;
        Assert.NotSame(previous, target.Image);
        Assert.False(target.Pending);
    }

    // contract: C-FRZ-3
    [WpfFact]
    public async Task Preparation_failure_is_logged_and_does_not_block_drawing()
    {
        var target = new Target("first");
        var log = new Log();
        using var service = new FrozenBackgroundService(Dispatcher.CurrentDispatcher, () => [target],
            (_, _, _) => Task.FromException(new UnauthorizedAccessException()), log);
        service.BeginDrawing();
        await service.CaptureTask;
        Assert.False(target.Pending);
        Assert.Null(target.Image);
        Assert.Equal(1, log.Errors);
    }

    // Roadmap Scenario 34: a display that shows the whiteboard is never captured.
    [WpfFact]
    public void A_whiteboard_display_leaving_or_joining_the_targets_recaptures_only_when_the_set_changes()
    {
        var first = new Target("first");
        var second = new Target("second");
        var included = new List<IFrozenBackgroundTarget> { first, second };
        var capture = new Capture();
        using var service = new FrozenBackgroundService(Dispatcher.CurrentDispatcher, () => included.ToArray(), capture.Run, new Log());
        service.BeginDrawing();
        Assert.Equal(["first", "second"], capture.Requests[0].Displays.Select(display => display.Id));

        service.TargetsChanged(); // nothing changed
        Assert.Single(capture.Requests);

        included.Remove(second); // a board opened on "second"
        service.TargetsChanged();
        Assert.True(capture.Requests[0].Token.IsCancellationRequested);
        Assert.Equal(["first"], capture.Requests[1].Displays.Select(display => display.Id));

        included.Add(second); // the board closed again
        service.TargetsChanged();
        Assert.Equal(["first", "second"], capture.Requests[2].Displays.Select(display => display.Id));
    }

    [WpfFact]
    public void When_every_display_shows_a_board_the_recapture_has_no_displays_to_capture()
    {
        var only = new Target("only");
        var included = new List<IFrozenBackgroundTarget> { only };
        var capture = new Capture();
        using var service = new FrozenBackgroundService(Dispatcher.CurrentDispatcher, () => included.ToArray(), capture.Run, new Log());
        service.BeginDrawing();

        included.Clear();
        service.TargetsChanged();

        Assert.True(capture.Requests[0].Token.IsCancellationRequested);
        Assert.Empty(capture.Requests[1].Displays);
    }

    // contract: C-FRZ-2
    [WpfFact]
    public void Pending_background_blocks_strokes_and_text_without_overriding_dialog_suspension()
    {
        var store = new DisplayCanvasStore();
        var tool = new ToolController(Drona.Core.Domain.Style.Style.Create(Swatches.All[0], 1, 4, 24));
        var canvas = new AnnotationCanvas(store, new UndoCoordinator(), tool, "first") { IsBackgroundPending = true };
        canvas.BeginDrag(new Point(10, 10));
        canvas.BeginTextEntry(new Point(10, 10));
        Assert.False(canvas.IsDragging);
        Assert.Empty(canvas.Children.OfType<TextEntryBox>());
        tool.IsInputSuspended = true;
        canvas.IsBackgroundPending = false;
        Assert.False(canvas.IsEnabled);
        tool.IsInputSuspended = false;
        canvas.BeginDrag(new Point(10, 10));
        Assert.True(canvas.IsDragging);
        canvas.IsBackgroundPending = true;
        Assert.False(canvas.IsDragging);
    }
}