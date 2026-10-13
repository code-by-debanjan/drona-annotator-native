using Drona.Core.Application;
using Drona.Core.Domain.Shapes;

namespace Drona.Core.Domain.History;

// Replaces one shape in place (its list index is kept): one command per picture move or resize gesture.
public sealed class ReplaceShapeCommand(DisplayCanvasStore store, string displayId, Shape before, Shape after) : IHistoryCommand
{
    public IReadOnlySet<string> DisplayIds { get; } = new HashSet<string> { displayId };

    public void Do() => Apply(after);

    public void Undo() => Apply(before);

    private void Apply(Shape shape)
    {
        var index = store.IndexOf(displayId, shape.Id);
        if (index >= 0) { store.ReplaceAt(displayId, index, shape); }
    }
}
