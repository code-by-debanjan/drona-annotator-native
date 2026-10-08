using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;
using Xunit;

namespace Drona.Core.Tests.Application.ToolOptions;

public class ToolbarGateTests
{
    [Fact]
    public void Starts_unlocked()
    {
        var gate = new ToolbarGate();

        Assert.False(gate.IsLocked);
        Assert.Null(gate.OwnerTool);
    }

    [Fact]
    public void Lock_sets_IsLocked_and_OwnerTool_and_raises_LockChanged()
    {
        var gate = new ToolbarGate();
        var raised = 0;
        gate.LockChanged += () => raised++;

        gate.Lock(Tool.Arrow);

        Assert.True(gate.IsLocked);
        Assert.Equal(Tool.Arrow, gate.OwnerTool);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Unlock_clears_IsLocked_and_OwnerTool_and_raises_LockChanged()
    {
        var gate = new ToolbarGate();
        gate.Lock(Tool.Text);
        var raised = 0;
        gate.LockChanged += () => raised++;

        gate.Unlock();

        Assert.False(gate.IsLocked);
        Assert.Null(gate.OwnerTool);
        Assert.Equal(1, raised);
    }
}
