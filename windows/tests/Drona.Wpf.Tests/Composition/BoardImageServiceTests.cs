using System.IO;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.Images;
using Drona.Core.Domain.Shapes;
using Drona.Wpf.Composition;
using Xunit;

namespace Drona.Wpf.Tests.Composition;

// Roadmap Scenario 36: adding pictures to the visible whiteboard.
public class BoardImageServiceTests
{
    private sealed class NoEffects : IModeEffects
    {
        public void SetOverlaysClickThrough(bool enabled) { }
        public void SetToolbarVisible(bool visible) { }
        public void SetHotkeyScopeActive(HotkeyScope scope, bool active) { }
        public void BeginFrozenBackgroundCapture() { }
        public void ReleaseFrozenBackground() { }
    }

    private sealed class Displays(params DisplayInfo[] displays) : IDisplayService
    {
        public event EventHandler? DisplaysChanged { add { } remove { } }
        public IReadOnlyList<DisplayInfo> GetDisplays() => displays;
    }

    private static readonly DisplayInfo Primary = new("p", "Display 1", new PixelRect(0, 0, 1920, 1080), 1.5, true);

    private sealed class Rig
    {
        public Rig(Func<string, Task<ImageAsset>>? load = null)
        {
            Mode = new ModeController(new NoEffects());
            Board = new WhiteboardController(Mode, () => ["p"]);
            Tool = new ToolController(Drona.Core.Domain.Style.Style.Create(Drona.Core.Domain.Style.Swatches.All[0], 1.0, 4, 24));
            Service = new BoardImageService(Board, Tool, new Displays(Primary), load ?? (path => Task.FromResult(Asset(path))));
        }

        public ModeController Mode { get; }
        public WhiteboardController Board { get; }
        public ToolController Tool { get; }
        public BoardImageService Service { get; }

        public IReadOnlyList<ImageShape> Pictures => Board.Store.ShapesFor("p").OfType<ImageShape>().ToArray();
    }

    private static ImageAsset Asset(string path, int width = 400, int height = 200) =>
        new(Guid.NewGuid(), System.IO.Path.GetFileName(path), ImageKind.Raster, [1], width, height);

    // contract: C-IMG-1
    [Fact]
    public async Task Nothing_is_added_while_no_board_is_visible()
    {
        var rig = new Rig();

        var closed = await rig.Service.AddAsync(["a.png"]);
        rig.Board.Open("p");
        rig.Mode.Handle(ModeEvent.ToggleClickThrough);
        var hidden = await rig.Service.AddAsync(["a.png"]);

        Assert.Equal(0, closed.Added);
        Assert.Equal(0, hidden.Added);
        Assert.Equal("Couldn't add the image: open a whiteboard and turn click-through off first.", closed.Message);
        Assert.Empty(rig.Pictures);
    }

    // contract: C-IMG-1, C-IMG-2
    [Fact]
    public async Task A_picture_is_centered_in_dips_selected_and_one_undo_step_and_edit_mode_starts()
    {
        var rig = new Rig();
        rig.Board.Open("p");

        var result = await rig.Service.AddAsync(["C:\\pics\\logo.png"]);

        Assert.Equal(1, result.Added);
        Assert.Equal("Added logo.png.", result.Message);
        var picture = Assert.Single(rig.Pictures);
        // 1920x1080 px at 150% is a 1280x720 DIP board; 400x200 fits and is centered.
        Assert.Equal(new Drona.Core.Domain.Geometry.Rect2(440, 260, 400, 200), picture.Bounds);
        Assert.Equal(picture.Id, rig.Board.ImageEdit.SelectedId);
        Assert.True(rig.Tool.ImageEditing);
        Assert.True(rig.Board.Undo.CanUndoFor("p"));

        rig.Board.Undo.Undo("p");
        Assert.Empty(rig.Pictures);
    }

    // contract: C-IMG-1
    [Fact]
    public async Task Several_files_cascade_each_one_undo_step_and_the_last_is_selected()
    {
        var rig = new Rig();
        rig.Board.Open("p");

        var result = await rig.Service.AddAsync(["a.png", "b.png", "c.png"]);

        Assert.Equal("Added 3 pictures.", result.Message);
        Assert.Equal([440d, 464d, 488d], rig.Pictures.Select(picture => picture.Bounds.X));
        Assert.Equal(rig.Pictures[2].Id, rig.Board.ImageEdit.SelectedId);

        rig.Board.Undo.Undo("p");
        Assert.Equal(2, rig.Pictures.Count);
    }

    // contract: C-IMG-1
    [Fact]
    public async Task A_bad_file_adds_nothing_and_does_not_stop_the_good_ones()
    {
        var rig = new Rig(path => path.EndsWith("bad.png", StringComparison.Ordinal)
            ? Task.FromException<ImageAsset>(new ImageLoadException("the file isn't a valid image"))
            : Task.FromResult(Asset(path)));
        rig.Board.Open("p");

        var failed = await rig.Service.AddAsync(["bad.png"]);
        var mixed = await rig.Service.AddAsync(["bad.png", "good.png"]);

        Assert.Equal("Couldn't add the image: bad.png: the file isn't a valid image.", failed.Message);
        Assert.Equal(0, failed.Added);
        Assert.Equal(1, mixed.Added);
        Assert.Equal("Added good.png. Couldn't add the image: bad.png: the file isn't a valid image.", mixed.Message);
        Assert.Single(rig.Pictures);
    }

    // contract: C-IMG-1
    [Fact]
    public async Task A_file_that_cannot_be_read_is_reported_instead_of_crashing()
    {
        var rig = new Rig(_ => Task.FromException<ImageAsset>(new IOException("The process cannot access the file because it is being used by another process.")));
        rig.Board.Open("p");

        var result = await rig.Service.AddAsync(["locked.png"]);

        Assert.Equal(0, result.Added);
        Assert.StartsWith("Couldn't add the image: locked.png: The process cannot access", result.Message);
    }

    // contract: C-IMG-1
    [Fact]
    public async Task A_board_holds_at_most_20_pictures()
    {
        var rig = new Rig();
        rig.Board.Open("p");
        await rig.Service.AddAsync(Enumerable.Range(0, 19).Select(index => $"{index}.png").ToArray());

        var result = await rig.Service.AddAsync(["x.png", "y.png"]);

        Assert.Equal(1, result.Added);
        Assert.Equal(20, rig.Pictures.Count);
        Assert.Contains("the whiteboard already has 20 pictures", result.Message);
    }

    // contract: C-IMG-1
    [Fact]
    public async Task A_board_closed_while_a_file_loads_gets_no_picture()
    {
        var gate = new TaskCompletionSource<ImageAsset>();
        var rig = new Rig(_ => gate.Task);
        rig.Board.Open("p");
        var pending = rig.Service.AddAsync(["slow.png"]);

        rig.Board.Close();
        gate.SetResult(Asset("slow.png"));
        var result = await pending;

        Assert.Equal(0, result.Added);
        Assert.Contains("the whiteboard was closed or hidden", result.Message);
        Assert.Empty(rig.Board.Store.ShapesFor("p"));
    }

    // contract: C-IMG-5
    [Fact]
    public async Task Pictures_stay_when_the_board_closes_and_edit_mode_ends()
    {
        var rig = new Rig();
        rig.Board.Open("p");
        await rig.Service.AddAsync(["a.png"]);

        rig.Board.Close();

        Assert.False(rig.Board.ImageEdit.HasSelection);
        rig.Board.Open("p");
        Assert.Single(rig.Pictures);
    }
}
