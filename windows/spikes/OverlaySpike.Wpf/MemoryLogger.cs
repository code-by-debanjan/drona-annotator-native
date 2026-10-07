using System.Diagnostics;
using System.IO;

namespace OverlaySpike.Wpf;

// Spec 5.8 budget check: samples private memory, working set and CPU% every 5s to a CSV a human
// can graph later. Roadmap Scenario 2 step 9.
internal sealed class MemoryLogger : IDisposable
{
    private readonly System.Timers.Timer _timer;
    private readonly string _csvPath;
    private readonly Process _process = Process.GetCurrentProcess();
    private TimeSpan _lastCpuTime;
    private DateTime _lastSampleAt = DateTime.UtcNow;

    public MemoryLogger(string csvPath)
    {
        _csvPath = csvPath;
        Directory.CreateDirectory(Path.GetDirectoryName(_csvPath)!);
        if (!File.Exists(_csvPath))
        {
            File.WriteAllText(_csvPath, "timestamp,privateMemoryBytes,workingSetBytes,cpuPercent" + Environment.NewLine);
        }

        _timer = new System.Timers.Timer(5000);
        _timer.Elapsed += (_, _) => Sample();
        _timer.Start();
        Sample();
    }

    private void Sample()
    {
        _process.Refresh();
        var now = DateTime.UtcNow;
        var cpuTime = _process.TotalProcessorTime;
        var elapsedMs = (now - _lastSampleAt).TotalMilliseconds;
        var cpuPercent = elapsedMs > 0
            ? (cpuTime - _lastCpuTime).TotalMilliseconds / elapsedMs / Environment.ProcessorCount * 100.0
            : 0.0;

        _lastCpuTime = cpuTime;
        _lastSampleAt = now;

        var line = $"{now:O},{_process.PrivateMemorySize64},{_process.WorkingSet64},{cpuPercent:F1}";
        File.AppendAllText(_csvPath, line + Environment.NewLine);
    }

    public void Dispose() => _timer.Dispose();
}
