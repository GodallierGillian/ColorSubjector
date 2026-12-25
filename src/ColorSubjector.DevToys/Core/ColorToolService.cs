using System.Globalization;
using ColorSubjector.Core.Colors;
using ColorSubjector.Core.Palettes;
using ColorSubjector.Models;
using ColorSubjector.Models.Colors;
using ColorSubjector.Models.Palettes;
using ColorSubjector.Resources;
using ColorSubjector.Utils.Exceptions;

namespace ColorSubjector.Core;

/// <summary>
/// Entry point of the business logic, shared by the graphical tool, the command line tool and the smart detection.
/// It has no dependency on DevToys, which makes it easy to unit test.
/// </summary>
public sealed class ColorToolService
{
    /// <summary>
    /// Analyzes a text typed by the user: parsing, conversions to every format and palette generation.
    /// </summary>
    /// <param name="input">Text to analyze (any supported notation).</param>
    /// <param name="analysis">The analysis, if the text is a color.</param>
    /// <returns>True if the text is a color.</returns>
    public bool TryAnalyze(string? input, out ColorAnalysis? analysis)
    {
        analysis = null;
        if (!ColorParser.TryParse(input, out Rgba color))
            return false;

        analysis = BuildAnalysis(input!.Trim(), color);
        return true;
    }

    /// <summary>Analyzes a text typed by the user, and throws if it is not a color.</summary>
    /// <param name="input">Text to analyze (any supported notation).</param>
    /// <returns>The analysis of the color.</returns>
    /// <exception cref="ColorParseException">The text is not a recognized color.</exception>
    public ColorAnalysis Analyze(string? input)
    {
        if (!TryAnalyze(input, out ColorAnalysis? analysis) || analysis is null)
        {
            throw new ColorParseException(
                input,
                string.Format(CultureInfo.CurrentCulture, Strings.ErrorInvalidColor, input ?? string.Empty));
        }

        return analysis;
    }

    /// <summary>
    /// Tells whether a clipboard text is, without ambiguity, a color (strict mode: #hex and CSS functions only).
    /// </summary>
    /// <param name="text">Clipboard text.</param>
    /// <param name="maxLength">Texts longer than this are ignored without being parsed.</param>
    /// <returns>True if the text is a color.</returns>
    public bool IsUnambiguousColor(string? text, int maxLength)
        => text is not null
        && text.Length <= maxLength
        && ColorParser.TryParse(text, strict: true, out _);

    /// <summary>Exports the palette of an analysis in the given format.</summary>
    /// <param name="palette">Palette to export.</param>
    /// <param name="format">Export format.</param>
    /// <returns>The generated code.</returns>
    public string Export(Palette palette, ExportFormat format) => PaletteExporter.Export(palette, format);

    /// <summary>
    /// Creates a random "pleasant" color: medium lightness and chroma in OKLCH, any hue.
    /// </summary>
    /// <param name="random">Random generator (a shared one by default; inject a seeded one in tests).</param>
    /// <returns>A random color as <c>#rrggbb</c>.</returns>
    public string CreateRandomColor(Random? random = null)
    {
        random ??= Random.Shared;
        double l = 0.45 + random.NextDouble() * 0.3;
        double c = 0.09 + random.NextDouble() * 0.12;
        double h = random.NextDouble() * 360;
        return ColorMath.FromOklchInGamut(l, c, h).Quantize().Hex;
    }

    /// <summary>Builds the complete analysis of an already parsed color.</summary>
    private static ColorAnalysis BuildAnalysis(string input, Rgba color)
        => new(input, color, ColorFormatter.All(color), PaletteGenerator.Generate(color));
}
