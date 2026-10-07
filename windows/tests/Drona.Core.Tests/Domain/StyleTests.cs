using System.Text.Json;
using Drona.Core.Domain.Style;
using Xunit;

namespace Drona.Core.Tests.Domain;

public class StyleTests
{
    private static readonly SwatchColor TestColor = Swatches.All[0];

    // contract: C-TOOL-4
    [Fact]
    public void Matches_shared_style_clamp_vector()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(SharedVectors.Path("geometry.json")));
        foreach (var testCase in document.RootElement.GetProperty("styleClamp").EnumerateArray())
        {
            var input = testCase.GetProperty("input");
            var expected = testCase.GetProperty("expected");

            var style = Style.Create(
                TestColor,
                input.GetProperty("opacity").GetDouble(),
                input.GetProperty("weight").GetDouble(),
                input.GetProperty("fontSize").GetDouble());

            Assert.Equal(expected.GetProperty("opacity").GetDouble(), style.Opacity, 0.001);
            Assert.Equal(expected.GetProperty("weight").GetDouble(), style.Weight, 0.001);
            Assert.Equal(expected.GetProperty("fontSize").GetDouble(), style.FontSize, 0.001);
        }
    }

    [Theory]
    [InlineData(0.5, 10, 10, 0.5, 10, 14)] // fontSize below 14 clamps up
    [InlineData(0.5, 25, 100, 0.5, 20, 72)] // weight and fontSize above max clamp down
    [InlineData(1.5, 10, 50, 1.0, 10, 50)] // opacity above 1.0 clamps down
    public void Clamps_each_field_independently(
        double opacity, double weight, double fontSize,
        double expectedOpacity, double expectedWeight, double expectedFontSize)
    {
        var style = Style.Create(TestColor, opacity, weight, fontSize);

        Assert.Equal(expectedOpacity, style.Opacity);
        Assert.Equal(expectedWeight, style.Weight);
        Assert.Equal(expectedFontSize, style.FontSize);
    }

    [Fact]
    public void Rounds_weight_and_font_size_to_integers()
    {
        var style = Style.Create(TestColor, 0.5, 4.6, 24.4);

        Assert.Equal(5, style.Weight);
        Assert.Equal(24, style.FontSize);
    }
}
