using Drona.Core.Application;
using Xunit;

namespace Drona.Core.Tests.Application;

// Roadmap Scenario 32: which display Undo, Redo and Clear all act on while per-display undo is on.
public class UndoTargetResolverTests
{
    // contract: C-HIST-6
    [Fact]
    public void A_known_pointer_display_wins_over_the_toolbar_display()
    {
        Assert.Equal("B", UndoTargetResolver.Resolve("B", "A"));
    }

    // contract: C-HIST-6
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void An_unknown_pointer_falls_back_to_the_toolbar_display(string? pointerDisplayId)
    {
        Assert.Equal("A", UndoTargetResolver.Resolve(pointerDisplayId, "A"));
    }
}
