namespace Drona.Core.Tests;

public static class SharedVectors
{
    public static string Path(string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(System.IO.Path.Combine(dir.FullName, "shared", "test-vectors")))
        {
            dir = dir.Parent;
        }

        return System.IO.Path.Combine(dir!.FullName, "shared", "test-vectors", file);
    }
}
