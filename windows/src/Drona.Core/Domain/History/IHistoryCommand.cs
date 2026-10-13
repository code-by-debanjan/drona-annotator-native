namespace Drona.Core.Domain.History;

public interface IHistoryCommand
{
    // The displays this command changes; per-display undo (Scenario 32) routes by this set.
    IReadOnlySet<string> DisplayIds { get; }

    void Do();

    void Undo();
}
