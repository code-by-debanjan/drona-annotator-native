namespace Drona.Core.Domain.History;

// Spec 3.3: one global history across all displays; a new commit clears Redo; depth cap 200.
public sealed class UndoCoordinator
{
    public const int MaxDepth = 200;

    private readonly LinkedList<IHistoryCommand> _undo = new();
    private readonly Stack<IHistoryCommand> _redo = new();

    public event EventHandler? Changed;

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    public void Execute(IHistoryCommand command)
    {
        command.Do();
        _undo.AddLast(command);
        _redo.Clear();
        while (_undo.Count > MaxDepth)
        {
            _undo.RemoveFirst();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Undo()
    {
        if (_undo.Last is not { } node)
        {
            return;
        }

        _undo.RemoveLast();
        node.Value.Undo();
        _redo.Push(node.Value);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Redo()
    {
        if (!_redo.TryPop(out var command))
        {
            return;
        }

        command.Do();
        _undo.AddLast(command);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
