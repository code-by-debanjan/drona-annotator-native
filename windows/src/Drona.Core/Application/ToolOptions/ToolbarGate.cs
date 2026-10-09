namespace Drona.Core.Application.ToolOptions;

// Tool options popup spec §5.1/§7.1: the popup and the toolbar are in opposite states at all
// times - exactly one of them is interactive. Every toolbar entry point (commands, shortcuts, grip
// drag, pointer handlers) must check IsLocked before doing anything.
public sealed class ToolbarGate
{
    public bool IsLocked { get; private set; }

    public Tool? OwnerTool { get; private set; }

    public event Action? LockChanged;

    public void Lock(Tool? owner = null)
    {
        IsLocked = true;
        OwnerTool = owner;
        LockChanged?.Invoke();
    }

    public void Unlock()
    {
        IsLocked = false;
        OwnerTool = null;
        LockChanged?.Invoke();
    }
}
