namespace ColorSubjector.Models.Colors;

/// <summary>A color written in a given format (one row of the conversion table).</summary>
/// <param name="Format">Localized name of the format.</param>
/// <param name="Value">The color written in this format.</param>
/// <param name="Hint">Optional localized remark about the format.</param>
public sealed record FormattedValue(string Format, string Value, string Hint = "");
