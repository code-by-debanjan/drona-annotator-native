namespace Drona.Wpf.Toolbar;

// Abstracts the real-time idle timer so ToolbarViewModel's collapse logic is testable with a fake
// clock instead of waiting on a wall-clock timer (Roadmap Scenario 15 plan step 6).
public interface IIdleTimer
{
    void Restart();

    void Stop();

    event EventHandler? Elapsed;
}
