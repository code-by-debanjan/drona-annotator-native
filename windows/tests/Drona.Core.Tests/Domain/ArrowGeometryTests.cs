using System.Text.Json;
using Drona.Core.Domain.Geometry;
using Xunit;

namespace Drona.Core.Tests.Domain;

public class ArrowGeometryTests
{
    // contract: C-TOOL-1
    [Fact]
    public void Matches_shared_arrow_head_vectors()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(SharedVectors.Path("geometry.json")));
        foreach (var testCase in document.RootElement.GetProperty("arrowHead").EnumerateArray())
        {
            var start = ReadVec2(testCase.GetProperty("start"));
            var end = ReadVec2(testCase.GetProperty("end"));
            var weight = testCase.GetProperty("weight").GetDouble();
            var expected = testCase.GetProperty("expected");

            var result = ArrowGeometry.Compute(start, end, weight);

            Assert.Equal(expected.GetProperty("headLength").GetDouble(), result.HeadLength, 0.01);
            AssertVec2(expected.GetProperty("pointA"), result.PointA);
            AssertVec2(expected.GetProperty("pointB"), result.PointB);
            AssertVec2(expected.GetProperty("shaftEnd"), result.ShaftEnd);
        }
    }

    [Fact]
    public void Zero_length_arrow_does_not_throw_or_produce_NaN()
    {
        var result = ArrowGeometry.Compute(new Vec2(50, 50), new Vec2(50, 50), 4);

        Assert.False(double.IsNaN(result.PointA.X) || double.IsNaN(result.PointA.Y));
        Assert.False(double.IsNaN(result.PointB.X) || double.IsNaN(result.PointB.Y));
        Assert.Equal(22.0, result.HeadLength, 0.01);
    }

    private static Vec2 ReadVec2(JsonElement element) => new(element[0].GetDouble(), element[1].GetDouble());

    private static void AssertVec2(JsonElement expected, Vec2 actual)
    {
        Assert.Equal(expected[0].GetDouble(), actual.X, 0.01);
        Assert.Equal(expected[1].GetDouble(), actual.Y, 0.01);
    }
}
