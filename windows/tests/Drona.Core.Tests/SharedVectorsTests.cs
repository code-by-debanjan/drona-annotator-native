using System.Text.Json;
using Xunit;

namespace Drona.Core.Tests;

public class SharedVectorsTests
{
    [Fact]
    public void Path_finds_the_shared_test_vectors_folder()
    {
        var path = SharedVectors.Path("geometry.json");

        Assert.True(File.Exists(path), $"Expected to find {path}");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        Assert.True(document.RootElement.TryGetProperty("arrowHead", out var arrowHead));
        Assert.Equal(2, arrowHead.GetArrayLength());
    }
}
