namespace OverlaySpike.Wpf;

using System.IO;

internal static class SpikeLog
{
    private static readonly string LogDirectory = Path.Combine(AppContext.BaseDirectory, "spike-logs");
    private static readonly string FilePath = Path.Combine(LogDirectory, "overlay-spike.log");

    static SpikeLog()
    {
        Directory.CreateDirectory(LogDirectory);
    }

    public static void Write(string message)
    {
        var line = $"{DateTimeOffset.Now:O} {message}";
        File.AppendAllText(FilePath, line + Environment.NewLine);
        Console.WriteLine(line);
    }
}
