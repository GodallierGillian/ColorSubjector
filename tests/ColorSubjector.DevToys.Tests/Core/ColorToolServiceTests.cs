using System.Text.Json;
using ColorSubjector.Core;
using ColorSubjector.Core.Colors;
using ColorSubjector.Models;
using ColorSubjector.Models.Colors;
using ColorSubjector.Models.Palettes;
using ColorSubjector.Utils.Exceptions;

namespace ColorSubjector.Tests.Core;

/// <summary>Tests of <see cref="ColorToolService"/>: parsing, conversions, palette, export and localization.</summary>
public sealed class ColorToolServiceTests
{
    private readonly ColorToolService _service = new();

    /// <summary>Every supported notation of the same blue gives the same color.</summary>
    [Theory]
    [InlineData("#3b82f6")]
    [InlineData("#3B82F6")]
    [InlineData("3b82f6")]
    [InlineData("  #3b82f6;  ")]
    [InlineData("rgb(59 130 246)")]
    [InlineData("rgb(59, 130, 246)")]
    [InlineData("rgba(59, 130, 246, 1)")]
    [InlineData("rgb(59 130 246 / 100%)")]
    [InlineData("0x3b82f6")]
    [InlineData("0xFF3B82F6")]
    [InlineData("59, 130, 246")]
    [InlineData("59 130 246")]
    public void TryAnalyze_AnySupportedNotation_ReturnsSameColor(string input)
    {
        bool success = _service.TryAnalyze(input, out ColorAnalysis? analysis);

        Assert.True(success);
        Assert.NotNull(analysis);
        Assert.Equal("#3b82f6", analysis.Color.Hex);
        Assert.False(analysis.Color.HasAlpha);
    }

    /// <summary>Functional notations of other color spaces are converted correctly.</summary>
    [Theory]
    [InlineData("hsl(0 100% 50%)", "#ff0000")]
    [InlineData("hsl(120deg, 100%, 25%)", "#008000")]
    [InlineData("hsl(0.5turn 100% 50%)", "#00ffff")]
    [InlineData("hsv(240, 100%, 100%)", "#0000ff")]
    [InlineData("hwb(0 100% 0%)", "#ffffff")]
    [InlineData("cmyk(0%, 100%, 100%, 0%)", "#ff0000")]
    [InlineData("oklch(62.8% 0.2577 29.23)", "#ff0000")]
    [InlineData("tomato", "#ff6347")]
    [InlineData("RebeccaPurple", "#663399")]
    [InlineData("#f00", "#ff0000")]
    public void TryAnalyze_OtherColorSpaces_ConvertsToExpectedHex(string input, string expectedHex)
    {
        Assert.True(_service.TryAnalyze(input, out ColorAnalysis? analysis));
        Assert.Equal(expectedHex, analysis!.Color.Hex);
    }

    /// <summary>Alpha is read from the hex, modern and legacy notations.</summary>
    [Theory]
    [InlineData("#3b82f680", 128)]
    [InlineData("rgba(59, 130, 246, 0.5)", 128)]
    [InlineData("rgb(59 130 246 / 50%)", 128)]
    [InlineData("0x803B82F6", 128)]
    [InlineData("transparent", 0)]
    public void TryAnalyze_WithAlpha_KeepsTransparency(string input, int expectedAlpha)
    {
        Assert.True(_service.TryAnalyze(input, out ColorAnalysis? analysis));
        Assert.Equal(expectedAlpha, analysis!.Color.A8);
        Assert.True(analysis.Color.HasAlpha);
    }

    /// <summary>Texts that are not colors are rejected.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("#12")]
    [InlineData("#gggggg")]
    [InlineData("rgb(1, 2)")]
    [InlineData("hsl(abc 10% 10%)")]
    [InlineData("notacolor")]
    [InlineData("foo(1 2 3)")]
    public void TryAnalyze_InvalidInput_ReturnsFalse(string? input)
    {
        Assert.False(_service.TryAnalyze(input, out ColorAnalysis? analysis));
        Assert.Null(analysis);
    }

    /// <summary>Analyze throws a business exception (with the input) on an invalid color.</summary>
    [Fact]
    public void Analyze_InvalidInput_ThrowsColorParseException()
    {
        ColorParseException ex = Assert.Throws<ColorParseException>(() => _service.Analyze("notacolor"));

        Assert.Equal("notacolor", ex.Input);
        Assert.Contains("notacolor", ex.Message);
    }

    /// <summary>The analysis contains every conversion and a complete palette built around the color.</summary>
    [Fact]
    public void Analyze_ValidColor_BuildsConversionsAndPalette()
    {
        ColorAnalysis analysis = _service.Analyze("#3b82f6");

        Assert.Equal(17, analysis.Conversions.Count);
        Assert.Contains(analysis.Conversions, c => c.Value == "rgb(59 130 246)");
        Assert.Contains(analysis.Conversions, c => c.Value == "#3b82f6ff");

        Palette palette = analysis.Palette;
        Assert.Equal(11, palette.Scale.Count);
        Assert.Single(palette.Scale, s => s.IsBase);
        Assert.Equal("#3b82f6", palette.Scale.Single(s => s.IsBase).Color.Hex);
        Assert.Equal(9, palette.Tints.Count);
        Assert.Equal(7, palette.Harmonies.Count);
        Assert.False(palette.IsNearlyNeutral);
        Assert.Equal(17, palette.Light.Roles.Count);
        Assert.Equal(9, palette.Dark.Checks.Count);
    }

    /// <summary>The scale goes from the lightest (50) to the darkest (950) step.</summary>
    [Theory]
    [InlineData("#3b82f6")]
    [InlineData("#ffcc00")]
    [InlineData("#808080")]
    [InlineData("#0b1d3a")]
    public void Analyze_Scale_IsSortedFromLightToDark(string input)
    {
        IReadOnlyList<Swatch> scale = _service.Analyze(input).Palette.Scale;

        double[] lightness = scale.Select(s => ColorMath.ToOklch(s.Color).L).ToArray();
        for (int i = 1; i < lightness.Length; i++)
            Assert.True(lightness[i] < lightness[i - 1], $"Step {scale[i].Label} is not darker than {scale[i - 1].Label}.");
    }

    /// <summary>The website themes always meet the WCAG contrasts of body text and buttons.</summary>
    [Theory]
    [InlineData("#3b82f6")]
    [InlineData("#ffeb3b")]
    [InlineData("#00ff00")]
    [InlineData("#1a1a1a")]
    [InlineData("#ffffff")]
    [InlineData("#e91e63")]
    public void Analyze_WebThemes_MeetMainContrasts(string input)
    {
        Palette palette = _service.Analyze(input).Palette;

        foreach (WebTheme theme in new[] { palette.Light, palette.Dark })
        {
            Assert.True(ColorMath.ContrastRatio(theme.Text, theme.Background) >= 7);
            Assert.True(ColorMath.ContrastRatio(theme.Link, theme.Background) >= 4.5);
            Assert.True(ColorMath.ContrastRatio(theme.Primary, theme.Background) >= 3);
            Assert.True(ColorMath.ContrastRatio(theme.OnPrimary, theme.Primary) >= 3);
        }
    }

    /// <summary>The strict detection only accepts unambiguous notations.</summary>
    [Theory]
    [InlineData("#fff", true)]
    [InlineData("rgb(1 2 3)", true)]
    [InlineData("oklch(62% 0.19 260)", true)]
    [InlineData("red", false)]
    [InlineData("123456", false)]
    [InlineData("1, 2, 3", false)]
    [InlineData(null, false)]
    public void IsUnambiguousColor_ReturnsExpectedResult(string? text, bool expected)
        => Assert.Equal(expected, _service.IsUnambiguousColor(text, maxLength: 80));

    /// <summary>Texts longer than the limit are ignored by the detection.</summary>
    [Fact]
    public void IsUnambiguousColor_TooLongText_ReturnsFalse()
        => Assert.False(_service.IsUnambiguousColor("#ffffff" + new string(' ', 100), maxLength: 80));

    /// <summary>Random colors are valid and reproducible with a seeded generator.</summary>
    [Fact]
    public void CreateRandomColor_WithSeed_IsDeterministicAndValid()
    {
        string first = _service.CreateRandomColor(new Random(42));
        string second = _service.CreateRandomColor(new Random(42));

        Assert.Equal(first, second);
        Assert.Matches("^#[0-9a-f]{6}$", first);
        Assert.True(_service.TryAnalyze(first, out _));
    }

    /// <summary>The JSON export is valid JSON and contains the scales and themes.</summary>
    [Fact]
    public void Export_Json_IsValidJson()
    {
        Palette palette = _service.Analyze("#3b82f6").Palette;

        using JsonDocument json = JsonDocument.Parse(_service.Export(palette, ExportFormat.Json));

        Assert.Equal("#3b82f6", json.RootElement.GetProperty("base").GetString());
        Assert.Equal(11, json.RootElement.GetProperty("primary").EnumerateObject().Count());
        Assert.True(json.RootElement.GetProperty("dark").TryGetProperty("on-primary", out _));
    }

    /// <summary>Every export format produces its characteristic syntax.</summary>
    [Theory]
    [InlineData(ExportFormat.CssVariables, "--primary-500:")]
    [InlineData(ExportFormat.Scss, "$primary-500:")]
    [InlineData(ExportFormat.TailwindV4, "@theme {")]
    [InlineData(ExportFormat.TailwindV3, "module.exports = {")]
    [InlineData(ExportFormat.Json, "\"neutral\": {")]
    public void Export_EachFormat_ContainsExpectedSyntax(ExportFormat format, string expected)
    {
        Palette palette = _service.Analyze("#3b82f6").Palette;

        Assert.Contains(expected, _service.Export(palette, format));
    }

    /// <summary>Labels are translated according to the current UI culture (English by default, French available).</summary>
    [Theory]
    [InlineData("en-US", "CSS name", "Complementary", "Palette generated from #3b82f6")]
    [InlineData("fr-FR", "Nom CSS", "Complémentaire", "Palette générée depuis #3b82f6")]
    [InlineData("de-DE", "CSS name", "Complementary", "Palette generated from #3b82f6")]
    public void Analyze_LabelsFollowUiCulture(string culture, string cssNameLabel, string harmony, string exportHeader)
    {
        using var scope = new CultureScope(culture);

        ColorAnalysis analysis = _service.Analyze("#3b82f6");

        Assert.Contains(analysis.Conversions, c => c.Format == cssNameLabel);
        Assert.Equal(harmony, analysis.Palette.Harmonies[0].Name);
        Assert.Contains(exportHeader, _service.Export(analysis.Palette, ExportFormat.CssVariables));
    }
}
