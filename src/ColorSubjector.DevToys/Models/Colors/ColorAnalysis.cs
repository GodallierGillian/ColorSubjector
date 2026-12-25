using ColorSubjector.Models.Palettes;

namespace ColorSubjector.Models.Colors;

/// <summary>Complete result of the analysis of a color typed by the user.</summary>
/// <param name="Input">Text typed by the user (trimmed).</param>
/// <param name="Color">Parsed color (may be transparent).</param>
/// <param name="Conversions">The color written in every supported format.</param>
/// <param name="Palette">Scales, harmonies and themes generated from the color.</param>
public sealed record ColorAnalysis(
    string Input,
    Rgba Color,
    IReadOnlyList<FormattedValue> Conversions,
    Palette Palette);
