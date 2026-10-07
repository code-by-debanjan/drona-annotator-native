using Drona.Core.Abstractions;

namespace Drona.Core.Diagnostics;

// Spec 3.13: 5 files of ~1 MB, rotated oldest-first. Pure System.IO, so it stays OS-agnostic in Core.
public sealed class RollingFileDiagnosticLog : IDiagnosticLog
{
    private const long MaxFileBytes = 1 * 1024 * 1024;
    private const int MaxFiles = 5;
    private const string FileName = "drona.log";

    private readonly string _directory;
    private readonly object _gate = new();

    public RollingFileDiagnosticLog(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(_directory);
    }

    public void Info(string category, string message) => Write("INFO", category, message);

    public void Warn(string category, string message) => Write("WARN", category, message);

    public void Error(string category, string message, Exception? exception = null) =>
        Write("ERROR", category, exception is null ? message : $"{message}: {exception}");

    private string CurrentFilePath => Path.Combine(_directory, FileName);

    private void Write(string level, string category, string message)
    {
        var line = $"{DateTimeOffset.UtcNow:O} [{level}] {category}: {message}{Environment.NewLine}";
        lock (_gate)
        {
            RollIfNeeded();
            File.AppendAllText(CurrentFilePath, line);
        }
    }

    private void RollIfNeeded()
    {
        var current = new FileInfo(CurrentFilePath);
        if (!current.Exists || current.Length < MaxFileBytes)
        {
            return;
        }

        for (var i = MaxFiles - 1; i >= 1; i--)
        {
            var source = Path.Combine(_directory, $"{FileName}.{i}");
            var destination = Path.Combine(_directory, $"{FileName}.{i + 1}");
            if (File.Exists(destination))
            {
                File.Delete(destination);
            }

            if (File.Exists(source))
            {
                File.Move(source, destination);
            }
        }

        File.Move(CurrentFilePath, Path.Combine(_directory, $"{FileName}.1"));
    }
}
