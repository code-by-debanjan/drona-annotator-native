using Drona.Core.Application;
using Drona.Core.Domain.Shapes;

namespace Drona.Core.Domain.History;

public sealed class ErasePixelsCommand(DisplayCanvasStore store, string displayId, IReadOnlyList<Shape> before, IReadOnlyList<Shape> after) : IHistoryCommand
{
    public IReadOnlySet<string> DisplayIds { get; } = new HashSet<string> { displayId };

    public void Do() => Apply(after);

    public void Undo() => Apply(before);

    private void Apply(IReadOnlyList<Shape> shapes)
    {
        foreach (var shape in shapes)
        {
            var index = store.IndexOf(displayId, shape.Id);
            if (index >= 0) { store.ReplaceAt(displayId, index, shape); }
        }
    }
}