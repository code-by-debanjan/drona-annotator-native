using System.Text.Json;
using Drona.Core.Domain.Geometry;
using Xunit;

namespace Drona.Core.Tests.Domain;

public class Rect2Tests
{
    // contract: C-TOOL-2
    [Fact]
    public void Matches_shared_rectangle_normalization_vectors()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(SharedVectors.Path("geometry.json")));
        foreach (var testCase in document.RootElement.GetProperty("rectNormalize").EnumerateArray())
        {
            var a = ReadVec2(testCase.GetProperty("a"));
            var b = ReadVec2(testCase.GetProperty("b"));
            var expected = testCase.GetProperty("expected");

            var result = Rect2.FromPoints(a, b);

            Assert.Equal(expected.GetProperty("x").GetDouble(), result.X, 0.01);
            Assert.Equal(expected.GetProperty("y").GetDouble(), result.Y, 0.01);
            Assert.Equal(expected.GetProperty("width").GetDouble(), result.Width, 0.01);
            Assert.Equal(expected.GetProperty("height").GetDouble(), result.Height, 0.01);
        }
    }

    [Fact]
    public void Normalizes_regardless_of_drag_direction()
    {
        var fromLowerRightToUpperLeft = Rect2.FromPoints(new Vec2(200, 150), new Vec2(100, 100));
        var fromUpperLeftToLowerRight = Rect2.FromPoints(new Vec2(100, 100), new Vec2(200, 150));

        Assert.Equal(fromUpperLeftToLowerRight, fromLowerRightToUpperLeft);
        Assert.True(fromLowerRightToUpperLeft.Width > 0 && fromLowerRightToUpperLeft.Height > 0);
    }

    private static Vec2 ReadVec2(JsonElement element) => new(element[0].GetDouble(), element[1].GetDouble());
}
