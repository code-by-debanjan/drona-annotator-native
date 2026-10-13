using System.IO;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Drona.Wpf.Toolbar;
using Xunit;

namespace Drona.Wpf.Tests.Toolbar;

// Roadmap Scenario 34: Undo, Redo, Clear all and the screenshots follow the whiteboard while it is shown.
public class ToolbarViewModelWhiteboardTests
{
    private sealed class NoEffects : IModeEffects
    {
        public void SetOverlaysClickThrough(bool enabled) { }
        public void SetToolbarVisible(bool visible) { }
        public void SetHotkeyScopeActive(HotkeyScope scope, bool active) { }
        public void BeginFrozenBackgroundCapture() { }
        public void ReleaseFrozenBackground() { }
    }

    private sealed class NoTimer : IIdleTimer
    {
        public event EventHandler? Elapsed { add { } remove { } }
        public void Restart() { }
        public void Stop() { }
    }

    private sealed class ThrowingCapture : IScreenCaptureService
    {
        public Task<CapturedImage> CaptureAsync(DisplayInfo display, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("must not capture a whiteboard display");
    }

    private sealed class CountingCapture : IScreenCaptureService
    {
        public int Calls { get; private set; }
        public Task<CapturedImage> CaptureAsync(DisplayInfo display, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(new CapturedImage([1, 2, 3, 255], 1, 1, 4, 1));
        }
    }

    private sealed class RecordingCompositor : IExportCompositor
    {
        public CapturedImage? Capture { get; private set; }
        public IReadOnlyList<Shape> Shapes { get; private set; } = [];
        public Task<byte[]> ComposeAsync(CapturedImage capture, IReadOnlyList<Shape> shapes, CancellationToken cancellationToken = default)
        {
            Capture = capture;
            Shapes = shapes;
            return Task.FromResult(new byte[] { 137, 80, 78, 71 });
        }
    }

    private sealed class FakeClipboard : IClipboardService
    {
        public int Sets { get; private set; }
        public void SetImage(CapturedImage image, byte[] png) => Sets++;
    }

    private static readonly Style TestStyle = Style.Create(Swatches.All[0], 1.0, 4, 24);

    private static RectShape NewShape() => new() { Style = TestStyle, Bounds = default };

    private sealed class Rig
    {
        public Rig()
        {
            Mode = new ModeController(new NoEffects());
            Board = new WhiteboardController(Mode, () => ["A", "B"]);
            Undo = new UndoCoordinator();
            Store = new DisplayCanvasStore();
            Model = new ToolbarViewModel(new ToolController(TestStyle), Undo, Store, Mode, new NoTimer(), null, new NoTimer(), Board);
            Model.ConfigureToolbarDisplay(() => "A");
        }

        public ModeController Mode { get; }
        public WhiteboardController Board { get; }
        public UndoCoordinator Undo { get; }
        public DisplayCanvasStore Store { get; }
        public ToolbarViewModel Model { get; }
    }

    // contract: C-WB-3
    [Fact]
    public void While_the_board_is_visible_undo_redo_and_clear_act_on_the_board_only()
    {
        var rig = new Rig();
        rig.Undo.Execute(new CommitShapeCommand(rig.Store, "A", NewShape()));
        rig.Board.Open("A");
        rig.Board.Undo.Execute(new CommitShapeCommand(rig.Board.Store, "A", NewShape()));
        rig.Board.Undo.Execute(new CommitShapeCommand(rig.Board.Store, "A", NewShape()));

        Assert.True(rig.Model.IsBoardVisible);
        Assert.True(rig.Model.CanUndo);
        Assert.True(rig.Model.HasShapes);

        rig.Model.UndoCommand.Execute(null);
        Assert.Single(rig.Board.Store.ShapesFor("A"));
        Assert.True(rig.Model.CanRedo);
        rig.Model.RedoCommand.Execute(null);
        Assert.Equal(2, rig.Board.Store.ShapesFor("A").Count);

        rig.Model.ClearAllCommand.Execute(null);
        Assert.Empty(rig.Board.Store.ShapesFor("A"));
        Assert.Single(rig.Store.ShapesFor("A"));
        Assert.True(rig.Undo.CanUndo);

        rig.Model.UndoCommand.Execute(null);
        Assert.Equal(2, rig.Board.Store.ShapesFor("A").Count);
    }

    // contract: C-WB-3
    [Fact]
    public void The_board_history_is_used_whatever_the_per_display_setting_says()
    {
        var rig = new Rig();
        rig.Model.PerDisplayUndo = false;
        rig.Board.Open("B");
        rig.Board.Undo.Execute(new CommitShapeCommand(rig.Board.Store, "B", NewShape()));

        rig.Model.UndoOn("A"); // the target display is ignored: the board's display is used

        Assert.Empty(rig.Board.Store.ShapesFor("B"));
    }

    // contract: C-WB-4
    [Fact]
    public void A_hidden_or_closed_board_leaves_undo_redo_and_clear_on_the_screen_marks()
    {
        var rig = new Rig();
        rig.Board.Open("A");
        rig.Board.Undo.Execute(new CommitShapeCommand(rig.Board.Store, "A", NewShape()));
        rig.Mode.Handle(ModeEvent.ToggleClickThrough); // click-through hides the board
        Assert.False(rig.Model.IsBoardVisible);
        rig.Undo.Execute(new CommitShapeCommand(rig.Store, "A", NewShape()));

        rig.Model.UndoCommand.Execute(null);

        Assert.Empty(rig.Store.ShapesFor("A"));
        Assert.Single(rig.Board.Store.ShapesFor("A"));
    }

    [Fact]
    public void Board_visibility_and_color_changes_are_announced()
    {
        var rig = new Rig();
        var changed = new List<string?>();
        rig.Model.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        rig.Board.Open("A");
        rig.Model.BoardColor = "#000000";

        Assert.Contains(nameof(ToolbarViewModel.IsBoardVisible), changed);
        Assert.Contains(nameof(ToolbarViewModel.BoardColor), changed);
        Assert.Equal("#000000", rig.Board.Color);
        Assert.Equal("#000000", rig.Model.BoardColor);
    }

    // contract: C-WB-6
    [Fact]
    public async Task Screenshots_of_a_board_display_use_the_board_color_and_marks_and_no_capture()
    {
        var rig = new Rig();
        var compositor = new RecordingCompositor();
        var clipboard = new FakeClipboard();
        var capture = new ThrowingCapture();
        var paths = new TempPaths();
        var display = new DisplayInfo("A", "Display 1", new PixelRect(0, 0, 1, 1), 1, true);
        rig.Model.ConfigureExport(new ExportService(capture, compositor, paths, clipboard: clipboard), () => display);
        rig.Board.Open("A");
        rig.Board.Color = "#336699";
        var mark = NewShape();
        rig.Board.Undo.Execute(new CommitShapeCommand(rig.Board.Store, "A", mark));
        rig.Undo.Execute(new CommitShapeCommand(rig.Store, "A", NewShape()));

        try
        {
            await rig.Model.CopyScreenshotCommand.ExecuteAsync(null);

            Assert.Equal(ToolbarViewModel.ScreenshotCopiedMessage, rig.Model.ExportStatus);
            Assert.Equal(1, clipboard.Sets);
            Assert.Equal([mark.Id], compositor.Shapes.Select(shape => shape.Id));
            Assert.Equal(new byte[] { 0x99, 0x66, 0x33, 255 }, compositor.Capture!.Bgra[..4]);

            await rig.Model.SaveScreenshotCommand.ExecuteAsync(null);
            Assert.StartsWith("Saved: ", rig.Model.ExportStatus);
        }
        finally { paths.Dispose(); }
    }

    // contract: C-WB-6
    [Fact]
    public async Task Screenshots_of_a_display_without_the_board_still_capture_the_screen()
    {
        var rig = new Rig();
        var capture = new CountingCapture();
        var compositor = new RecordingCompositor();
        var clipboard = new FakeClipboard();
        var paths = new TempPaths();
        var onB = new DisplayInfo("B", "Display 2", new PixelRect(0, 0, 1, 1), 1, false);
        var screenMark = NewShape();
        rig.Undo.Execute(new CommitShapeCommand(rig.Store, "B", screenMark));
        rig.Model.ConfigureExport(new ExportService(capture, compositor, paths, clipboard: clipboard), () => onB);
        rig.Board.Open("A"); // the board is on A; the screenshot is of B

        try
        {
            await rig.Model.CopyScreenshotCommand.ExecuteAsync(null);

            Assert.Equal(1, capture.Calls);
            Assert.Equal([screenMark.Id], compositor.Shapes.Select(shape => shape.Id));
        }
        finally { paths.Dispose(); }
    }

    private sealed class TempPaths : IAppPaths, IDisposable
    {
        public string AppDataDirectory { get; } = Path.Combine(Path.GetTempPath(), "DronaBoardExport", Guid.NewGuid().ToString());
        public string SettingsFilePath => Path.Combine(AppDataDirectory, "settings.json");
        public string LogsDirectory => AppDataDirectory;
        public string ExportsDirectory => Path.Combine(AppDataDirectory, "Pictures", "Drona");
        public void Dispose() { if (Directory.Exists(AppDataDirectory)) { Directory.Delete(AppDataDirectory, true); } }
    }
}
