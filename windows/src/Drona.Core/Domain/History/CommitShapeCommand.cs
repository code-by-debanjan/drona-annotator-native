using Drona.Core.Application;
using Drona.Core.Domain.Shapes;

namespace Drona.Core.Domain.History;

public sealed class CommitShapeCommand(DisplayCanvasStore store, string displayId, Shape shape) : IHistoryCommand
{
    public void Do() => store.Add(displayId, shape);

    public void Undo() => store.RemoveById(displayId, shape.Id);
}
