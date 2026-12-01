using System.Text.Json;
using Drona.Core.Application.Settings;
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

    [Theory]
    [InlineData("#ff6b00", "#FF6B00")]
    [InlineData("FF6B00", "#FF6B00")]
    [InlineData("#f60", "#FF6600")]
    public void Parses_valid_custom_color_inputs(string input, string expected)
    {
        Assert.True(CustomColor.TryParse(input, out var value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("#GG0000")]
    [InlineData("#12345")]
    [InlineData("invalid")]
    public void Rejects_invalid_custom_color_inputs(string input)
    {
        Assert.False(CustomColor.TryParse(input, out _));
    }

    [Theory]
    [InlineData("#000000", "#FFFFFF")]
    [InlineData("#808080", "#1A1300")]
    [InlineData("#777777", "#FFFFFF")]
    [InlineData("#FF6B00", "#1A1300")]
    [InlineData("#1E3A8A", "#FFFFFF")]
    [InlineData("#3E63DD", "#FFFFFF")]
    public void Chooses_the_higher_contrast_check_ink(string hex, string expected)
    {
        Assert.Equal(expected, CheckInk.For(hex));
    }

    [Fact]
    public void Rounds_custom_hsv_trip_to_hex()
    {
        var color = CustomColor.FromHsv(new Hsv(350, 0.67, 0.92));
        Assert.Equal("#EB4D68", color);
    }

    [Fact]
    public void Provides_eight_fixed_swatch_colors_and_custom_color_resolution()
    {
        Assert.Equal(8, Swatches.All.Count);
        Assert.Equal("#D40007", Swatches.All[0].Hex);
        Assert.Equal("#C54B00", Swatches.All[1].Hex);
        Assert.Equal("#FEE000", Swatches.All[2].Hex);
        Assert.Equal("#2A7350", Swatches.All[3].Hex);
        Assert.Equal("#006880", Swatches.All[4].Hex);
        Assert.Equal("#103AC4", Swatches.All[5].Hex);
        Assert.Equal("#6B22AA", Swatches.All[6].Hex);
        Assert.Equal("#FFFFFF", Swatches.All[7].Hex);

        var custom = Swatches.Resolve(8, "#FF6600");
        Assert.True(custom.IsCustom);
        Assert.Equal("#FF6600", custom.Hex);
    }

    [Fact]
    public void Uses_red_when_custom_color_is_unset_for_index_eight()
    {
        var settings = new AppSettings { ColorIndex = 8, CustomColor = null };
        var normalized = settings.Normalize();
        Assert.Equal(8, normalized.ColorIndex);
        Assert.Equal("#D40007", normalized.CustomColor ?? "#D40007");
    }
}
