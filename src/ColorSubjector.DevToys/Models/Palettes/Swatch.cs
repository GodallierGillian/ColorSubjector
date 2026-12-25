using ColorSubjector.Models.Colors;

namespace ColorSubjector.Models.Palettes;

/// <summary>A labeled color of a palette.</summary>
/// <param name="Label">Label displayed with the color (scale step, harmony angle…).</param>
/// <param name="Color">The color itself.</param>
/// <param name="IsBase">True if this swatch is the base color typed by the user.</param>
public sealed record Swatch(string Label, Rgba Color, bool IsBase = false);
