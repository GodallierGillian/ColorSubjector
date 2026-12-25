using System.Globalization;
using ColorSubjector.Models;
using ColorSubjector.Models.Colors;
using ColorSubjector.Resources;

namespace ColorSubjector.Core.Colors;

/// <summary>Produces the textual representations of a color in every usual format.</summary>
public static class ColorFormatter
{
    /// <summary>Formats the color as <c>#rrggbb</c> (alpha ignored).</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string Hex(Rgba c) => c.Hex;

    /// <summary>Formats the color as <c>#rrggbbaa</c>.</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string Hex8(Rgba c) => $"#{c.R8:x2}{c.G8:x2}{c.B8:x2}{c.A8:x2}";

    /// <summary>Shortest usual CSS notation: <c>#rrggbb</c>, or <c>#rrggbbaa</c> if the color is transparent.</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string CssHex(Rgba c) => c.HasAlpha ? Hex8(c) : Hex(c);

    /// <summary>Formats the color with the modern CSS syntax <c>rgb(r g b / a)</c>.</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string Rgb(Rgba c)
        => c.HasAlpha ? $"rgb({c.R8} {c.G8} {c.B8} / {Alpha(c)})" : $"rgb({c.R8} {c.G8} {c.B8})";

    /// <summary>Formats the color with the legacy CSS syntax <c>rgb(r, g, b)</c> / <c>rgba(r, g, b, a)</c>.</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string RgbLegacy(Rgba c)
        => c.HasAlpha ? $"rgba({c.R8}, {c.G8}, {c.B8}, {Alpha(c)})" : $"rgb({c.R8}, {c.G8}, {c.B8})";

    /// <summary>Formats the color with the modern CSS syntax <c>hsl(h s% l% / a)</c>.</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string Hsl(Rgba c)
    {
        Hsl h = ColorMath.ToHsl(c);
        return $"hsl({Hue(h.H)} {N(h.S * 100, 1)}% {N(h.L * 100, 1)}%{AlphaSuffix(c)})";
    }

    /// <summary>Formats the color with the legacy CSS syntax <c>hsl(h, s%, l%)</c> / <c>hsla(…)</c>.</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string HslLegacy(Rgba c)
    {
        Hsl h = ColorMath.ToHsl(c);
        return c.HasAlpha
            ? $"hsla({Hue(h.H)}, {N(h.S * 100, 1)}%, {N(h.L * 100, 1)}%, {Alpha(c)})"
            : $"hsl({Hue(h.H)}, {N(h.S * 100, 1)}%, {N(h.L * 100, 1)}%)";
    }

    /// <summary>Formats the color as <c>hsv(h, s%, v%)</c>.</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string Hsv(Rgba c)
    {
        Hsv h = ColorMath.ToHsv(c);
        return $"hsv({Hue(h.H)}, {N(h.S * 100, 1)}%, {N(h.V * 100, 1)}%)";
    }

    /// <summary>Formats the color with the CSS syntax <c>hwb(h w% b% / a)</c>.</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string Hwb(Rgba c)
    {
        Hwb h = ColorMath.ToHwb(c);
        return $"hwb({Hue(h.H)} {N(h.W * 100, 1)}% {N(h.B * 100, 1)}%{AlphaSuffix(c)})";
    }

    /// <summary>Formats the color as <c>cmyk(c%, m%, y%, k%)</c> (naive conversion).</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string Cmyk(Rgba c)
    {
        Cmyk k = ColorMath.ToCmyk(c);
        return $"cmyk({N(k.C * 100, 0)}%, {N(k.M * 100, 0)}%, {N(k.Y * 100, 0)}%, {N(k.K * 100, 0)}%)";
    }

    /// <summary>Formats the color with the CSS syntax <c>lab(L% a b / alpha)</c>.</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string Lab(Rgba c)
    {
        Lab l = ColorMath.ToLab(c);
        return $"lab({N(l.L, 2)}% {N(l.A, 2)} {N(l.B, 2)}{AlphaSuffix(c)})";
    }

    /// <summary>Formats the color with the CSS syntax <c>lch(L% C H / alpha)</c>.</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string Lch(Rgba c)
    {
        Lch l = ColorMath.ToLch(c);
        return $"lch({N(l.L, 2)}% {N(l.C, 2)} {N(l.C < 0.01 ? 0 : l.H, 2)}{AlphaSuffix(c)})";
    }

    /// <summary>Formats the color with the CSS syntax <c>oklab(L a b / alpha)</c>.</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string Oklab(Rgba c)
    {
        Lab l = ColorMath.ToOklab(c);
        return $"oklab({N(l.L, 4)} {N(l.A, 4)} {N(l.B, 4)}{AlphaSuffix(c)})";
    }

    /// <summary>Formats the color with the CSS syntax <c>oklch(L% C H / alpha)</c>.</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>The formatted color.</returns>
    public static string Oklch(Rgba c)
    {
        Lch l = ColorMath.ToOklch(c);
        return $"oklch({N(l.L * 100, 2)}% {N(l.C, 4)} {N(l.C < 0.0005 ? 0 : l.H, 2)}{AlphaSuffix(c)})";
    }

    /// <summary>Writes the color in every supported format (rows of the conversion table).</summary>
    /// <param name="c">Color to format.</param>
    /// <returns>Format name, value and optional remark, with localized labels.</returns>
    public static IReadOnlyList<FormattedValue> All(Rgba c)
    {
        (string name, double distance) = CssNamedColors.Nearest(c);
        string nameHint = distance < 0.0005
            ? Strings.HintExactMatch
            : string.Format(CultureInfo.CurrentCulture, Strings.HintNearestName, N(distance, 3));
        int dec = (c.R8 << 16) | (c.G8 << 8) | c.B8;

        return
        [
            new("HEX", Hex(c)),
            new(Strings.FormatHexAlpha, Hex8(c)),
            new(Strings.FormatRgbCss, Rgb(c)),
            new(Strings.FormatRgbLegacy, RgbLegacy(c)),
            new(Strings.FormatHslCss, Hsl(c)),
            new(Strings.FormatHslLegacy, HslLegacy(c)),
            new("HSV / HSB", Hsv(c)),
            new("HWB", Hwb(c)),
            new("CMYK", Cmyk(c), Strings.HintCmyk),
            new("OKLCH", Oklch(c), Strings.HintOklch),
            new("OKLab", Oklab(c)),
            new("CIE Lab", Lab(c), Strings.HintD50),
            new("CIE LCH", Lch(c), Strings.HintD50),
            new(Strings.FormatCssName, name, nameHint),
            new(Strings.FormatDecimal, dec.ToString(CultureInfo.InvariantCulture), Strings.HintDecimal),
            new("ARGB (.NET / Android)", $"0x{c.A8:X2}{c.R8:X2}{c.G8:X2}{c.B8:X2}"),
            new(Strings.FormatShaderVector, $"({N(c.R, 3)}, {N(c.G, 3)}, {N(c.B, 3)}, {N(c.A, 3)})"),
        ];
    }

    /// <summary>Formats a number with the invariant culture, rounded to <paramref name="decimals"/> digits, without useless zeros.</summary>
    /// <param name="value">Number to format.</param>
    /// <param name="decimals">Maximum number of decimals.</param>
    /// <returns>The formatted number (never "-0").</returns>
    public static string N(double value, int decimals)
    {
        double r = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
        if (r == 0)
            r = 0; // avoids "-0"

        return r.ToString("0." + new string('#', Math.Max(decimals, 0)), CultureInfo.InvariantCulture);
    }

    /// <summary>Hue rounded to 0.1° (359.96° is displayed as 0, not 360).</summary>
    private static string Hue(double h) => N(Math.Round(h, 1) >= 360 ? 0 : h, 1);

    /// <summary>Alpha rounded to 3 decimals.</summary>
    private static string Alpha(Rgba c) => N(c.A, 3);

    /// <summary>" / alpha" suffix of the modern CSS syntaxes, empty if the color is opaque.</summary>
    private static string AlphaSuffix(Rgba c) => c.HasAlpha ? $" / {Alpha(c)}" : string.Empty;
}
