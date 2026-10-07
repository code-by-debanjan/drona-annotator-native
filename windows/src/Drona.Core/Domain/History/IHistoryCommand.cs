namespace Drona.Core.Domain.History;

public interface IHistoryCommand
{
    void Do();

    void Undo();
}
