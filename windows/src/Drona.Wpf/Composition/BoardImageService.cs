using System.IO;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Images;
using Drona.Core.Domain.Shapes;
using CoreStyle = Drona.Core.Domain.Style.Style;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf.Composition;

public sealed record BoardImageResult(int Added, IReadOnlyList<string> Errors, string? AddedName = null)
{
    // The toolbar status text.
    public string Message
    {
        get
        {
            var failure = Errors.Count == 0 ? string.Empty : $"Couldn't add the image: {Errors[0]}.";
            if (Added == 0) { return failure; }
            var success = Added == 1 ? $"Added {AddedName}." : $"Added {Added} pictures.";
            return failure.Length == 0 ? success : $"{success} {failure}";
        }
    }
}

// Spec 3.17: adds picture files to the visible whiteboard (placement, history, selection, edit mode, limits).
public sealed class BoardImageService(WhiteboardController board, ToolController tool, IDisplayService displays,
    Func<string, Task<ImageAsset>>? load = null)
{
    private readonly Func<string, Task<ImageAsset>> _load = load ?? (path => ImageAssetLoader.LoadAsync(path));

    public async Task<BoardImageResult> AddAsync(IReadOnlyList<string> paths)
    {
        if (!board.IsVisible || board.DisplayId is not { } displayId)
        {
            return new BoardImageResult(0, ["open a whiteboard and turn click-through off first"]);
        }

        if (displays.GetDisplays().FirstOrDefault(display => display.Id == displayId) is not { } boardDisplay)
        {
            return new BoardImageResult(0, ["the whiteboard's display isn't connected"]);
        }

        var boardWidth = boardDisplay.Bounds.Width / boardDisplay.Scale;
        var boardHeight = boardDisplay.Bounds.Height / boardDisplay.Scale;
        var existing = board.Store.ShapesFor(displayId).OfType<ImageShape>().Count();
        var errors = new List<string>();
        var added = new List<ImageShape>();

        foreach (var path in paths)
        {
            if (existing + added.Count >= ImageLimits.MaxImagesPerBoard)
            {
                errors.Add($"the whiteboard already has {ImageLimits.MaxImagesPerBoard} pictures");
                break;
            }

            ImageAsset asset;
            try { asset = await _load(path); }
            catch (ImageLoadException exception) { errors.Add($"{Path.GetFileName(path)}: {exception.Message}"); continue; }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                errors.Add($"{Path.GetFileName(path)}: {exception.Message.TrimEnd('.')}");
                continue;
            }

            if (!board.IsVisible || board.DisplayId != displayId)
            {
                errors.Add("the whiteboard was closed or hidden");
                break;
            }

            var rect = ImageGeometry.Place(asset.Width, asset.Height, boardWidth, boardHeight);
            var offset = added.Count * ImageGeometry.CascadeOffset;
            var shape = new ImageShape
            {
                Asset = asset,
                Bounds = rect with { X = rect.X + offset, Y = rect.Y + offset },
                Style = CoreStyle.Create(Swatches.All[0], 1.0, 4, 24),
            };
            board.Undo.Execute(new CommitShapeCommand(board.Store, displayId, shape));
            added.Add(shape);
        }

        if (added.Count > 0)
        {
            board.ImageEdit.Select(added[^1].Id);
            tool.ImageEditing = true;
        }

        return new BoardImageResult(added.Count, errors, added.Count == 1 ? added[0].Asset.FileName : null);
    }
}
