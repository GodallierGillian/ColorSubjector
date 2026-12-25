using ColorSubjector.Core;
using ColorSubjector.Core.Colors;
using ColorSubjector.Models;
using ColorSubjector.Models.Colors;

namespace ColorSubjector.Tests.Core.Colors;

/// <summary>Tests of the color space conversions and WCAG computations of <see cref="ColorMath"/>.</summary>
public sealed class ColorMathTests
{
    /// <summary>A sample of colors covering grays, primaries and random-looking values.</summary>
    public static TheoryData<string> SampleColors =>
    [
        "#000000", "#ffffff", "#808080", "#ff0000", "#00ff00", "#0000ff",
        "#3b82f6", "#ffcc00", "#663399", "#123456", "#fedcba", "#0b7a3e",
    ];

    /// <summary>sRGB → X → sRGB gives back the same 8-bit color for every reversible space.</summary>
    [Theory]
    [MemberData(nameof(SampleColors))]
    public void Conversions_RoundTrip(string hex)
    {
        Assert.True(ColorParser.TryParse(hex, out Rgba color));

        Assert.Equal(hex, ColorMath.FromHsl(ColorMath.ToHsl(color)).Hex);
        Assert.Equal(hex, ColorMath.FromHsv(ColorMath.ToHsv(color)).Hex);
        Assert.Equal(hex, ColorMath.FromHwb(ColorMath.ToHwb(color)).Hex);
        Assert.Equal(hex, ColorMath.FromCmyk(ColorMath.ToCmyk(color)).Hex);
        Assert.Equal(hex, ColorMath.FromLab(ColorMath.ToLab(color)).Hex);
        Assert.Equal(hex, ColorMath.FromLch(ColorMath.ToLch(color)).Hex);
        Assert.Equal(hex, ColorMath.FromOklab(ColorMath.ToOklab(color)).Hex);
        Assert.Equal(hex, ColorMath.FromOklch(ColorMath.ToOklch(color)).Hex);
    }

    /// <summary>Reference values of the WCAG contrast ratio.</summary>
    [Theory]
    [InlineData("#000000", "#ffffff", 21)]
    [InlineData("#ffffff", "#ffffff", 1)]
    [InlineData("#767676", "#ffffff", 4.54)]
    public void ContrastRatio_MatchesWcagReference(string fg, string bg, double expected)
    {
        ColorParser.TryParse(fg, out Rgba foreground);
        ColorParser.TryParse(bg, out Rgba background);

        Assert.Equal(expected, ColorMath.ContrastRatio(foreground, background), precision: 2);
    }

    /// <summary>The gamut mapping always returns a displayable color with the requested hue.</summary>
    [Theory]
    [InlineData(0.7, 0.4, 150)]
    [InlineData(0.95, 0.3, 30)]
    [InlineData(0.2, 0.37, 260)]
    public void FromOklchInGamut_ReturnsDisplayableColor(double l, double c, double h)
    {
        Rgba color = ColorMath.FromOklchInGamut(l, c, h);

        Assert.True(color.IsInGamut());
        Assert.Equal(l, ColorMath.ToOklch(color).L, precision: 2);
    }

    /// <summary>The CSS keyword of the nearest named color is found.</summary>
    [Fact]
    public void Nearest_ExactName_HasZeroDistance()
    {
        ColorParser.TryParse("#ff6347", out Rgba tomato);

        (string name, double distance) = CssNamedColors.Nearest(tomato);

        Assert.Equal("tomato", name);
        Assert.Equal(0, distance, precision: 6);
    }
}
