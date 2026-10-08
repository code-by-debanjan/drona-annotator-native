using System.Windows.Threading;

namespace Drona.Wpf.Toolbar;

// Fires once after `interval` of no activity; callers restart it on every activity (Roadmap
// Scenario 15 plan step 5).
public sealed class DispatcherIdleTimer : IIdleTimer
{
    private readonly DispatcherTimer _timer;

    public DispatcherIdleTimer(TimeSpan interval)
    {
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = interval };
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            Elapsed?.Invoke(this, EventArgs.Empty);
        };
    }

    public event EventHandler? Elapsed;

    public void Restart()
    {
        _timer.Stop();
        _timer.Start();
    }

    public void Stop() => _timer.Stop();
}
