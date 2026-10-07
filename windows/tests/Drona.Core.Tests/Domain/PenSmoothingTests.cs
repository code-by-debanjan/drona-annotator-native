using System.Text.Json;
using Drona.Core.Domain.Geometry;
using Xunit;

namespace Drona.Core.Tests.Domain;

public class PenSmoothingTests
{
    // contract: C-TOOL-3
    [Fact]
    public void Matches_shared_pen_smoothing_vectors()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(SharedVectors.Path("pen-smoothing.json")));
        foreach (var testCase in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            var points = testCase.GetProperty("points").EnumerateArray().Select(ReadVec2).ToList();
            var minDistance = testCase.GetProperty("minDistance").GetDouble();
            var expected = testCase.GetProperty("expected");

            var result = PenSmoothing.Smooth(points, minDistance);

            AssertVec2List(expected.GetProperty("keptPoints"), result.KeptPoints);
            AssertNullableVec2(expected.GetProperty("start"), result.Start);
            AssertNullableVec2(expected.GetProperty("lineTo"), result.LineTo);

            var expectedSegments = expected.GetProperty("segments").EnumerateArray().ToList();
            Assert.Equal(expectedSegments.Count, result.Segments.Count);
            for (var i = 0; i < expectedSegments.Count; i++)
            {
                AssertVec2(expectedSegments[i].GetProperty("control"), result.Segments[i].Control);
                AssertVec2(expectedSegments[i].GetProperty("end"), result.Segments[i].End);
            }
        }
    }

    [Fact]
    public void Single_point_stroke_has_no_line_or_segments()
    {
        var result = PenSmoothing.Smooth([new Vec2(5, 5)]);

        Assert.Equal(new Vec2(5, 5), result.Start);
        Assert.Empty(result.Segments);
        Assert.Null(result.LineTo);
    }

    [Fact]
    public void Empty_stroke_produces_an_empty_result()
    {
        var result = PenSmoothing.Smooth([]);

        Assert.Null(result.Start);
        Assert.Empty(result.KeptPoints);
        Assert.Null(result.LineTo);
    }

    private static Vec2 ReadVec2(JsonElement element) => new(element[0].GetDouble(), element[1].GetDouble());

    private static void AssertVec2(JsonElement expected, Vec2 actual)
    {
        Assert.Equal(expected[0].GetDouble(), actual.X, 0.001);
        Assert.Equal(expected[1].GetDouble(), actual.Y, 0.001);
    }

    private static void AssertNullableVec2(JsonElement expected, Vec2? actual)
    {
        if (expected.ValueKind == JsonValueKind.Null)
        {
            Assert.Null(actual);
            return;
        }

        Assert.NotNull(actual);
        AssertVec2(expected, actual!.Value);
    }

    private static void AssertVec2List(JsonElement expected, IReadOnlyList<Vec2> actual)
    {
        var expectedPoints = expected.EnumerateArray().ToList();
        Assert.Equal(expectedPoints.Count, actual.Count);
        for (var i = 0; i < expectedPoints.Count; i++)
        {
            AssertVec2(expectedPoints[i], actual[i]);
        }
    }
}
