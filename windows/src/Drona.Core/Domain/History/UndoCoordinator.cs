namespace Drona.Core.Domain.History;

// Spec 3.3: one global history across all displays; a new commit clears Redo; depth cap 200.
// With PerDisplay on (Scenario 32) the same ordered list is read per display: Undo/Redo act on the
// target display's own entries, a new mark clears only that display's Redo, the cap applies per display.
public sealed class UndoCoordinator
{
    public const int MaxDepth = 200;

    private readonly LinkedList<IHistoryCommand> _undo = new();
    private readonly List<IHistoryCommand> _redo = []; // top of the stack is the last element

    public event EventHandler? Changed;

    public bool PerDisplay { get; private set; }

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    public bool CanUndoFor(string displayId) => PerDisplay ? _undo.Any(command => command.DisplayIds.Contains(displayId)) : CanUndo;

    public bool CanRedoFor(string displayId) => PerDisplay ? _redo.Any(command => command.DisplayIds.Contains(displayId)) : CanRedo;

    // Changing the mode drops all Undo/Redo entries (marks stay), so no stale entry can outlive it.
    public void SetPerDisplay(bool perDisplay)
    {
        if (PerDisplay == perDisplay)
        {
            return;
        }

        PerDisplay = perDisplay;
        _undo.Clear();
        _redo.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Execute(IHistoryCommand command)
    {
        command.Do();
        _undo.AddLast(command);
        if (PerDisplay)
        {
            _redo.RemoveAll(entry => entry.DisplayIds.Overlaps(command.DisplayIds));
            foreach (var displayId in command.DisplayIds)
            {
                TrimDisplay(displayId);
            }
        }
        else
        {
            _redo.Clear();
            while (_undo.Count > MaxDepth)
            {
                _undo.RemoveFirst();
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    // displayId is ignored in global mode; in per-display mode a null target does nothing.
    public void Undo(string? displayId = null)
    {
        if (FindLastUndo(displayId) is not { } node)
        {
            return;
        }

        _undo.Remove(node);
        node.Value.Undo();
        _redo.Add(node.Value);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Redo(string? displayId = null)
    {
        var index = FindTopRedo(displayId);
        if (index < 0)
        {
            return;
        }

        var command = _redo[index];
        _redo.RemoveAt(index);
        command.Do();
        _undo.AddLast(command);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private LinkedListNode<IHistoryCommand>? FindLastUndo(string? displayId)
    {
        if (!PerDisplay)
        {
            return _undo.Last;
        }

        for (var node = displayId is null ? null : _undo.Last; node is not null; node = node.Previous)
        {
            if (node.Value.DisplayIds.Contains(displayId!))
            {
                return node;
            }
        }

        return null;
    }

    private int FindTopRedo(string? displayId)
    {
        if (!PerDisplay)
        {
            return _redo.Count - 1;
        }

        for (var index = displayId is null ? -1 : _redo.Count - 1; index >= 0; index--)
        {
            if (_redo[index].DisplayIds.Contains(displayId!))
            {
                return index;
            }
        }

        return -1;
    }

    private void TrimDisplay(string displayId)
    {
        var count = _undo.Count(command => command.DisplayIds.Contains(displayId));
        for (var node = _undo.First; node is not null && count > MaxDepth;)
        {
            var next = node.Next;
            if (node.Value.DisplayIds.Contains(displayId))
            {
                _undo.Remove(node);
                count--;
            }

            node = next;
        }
    }
}
