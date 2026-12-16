using System.Globalization;

namespace ColorSubjector.Colors;

public sealed record FormattedValue(string Format, string Value, string Hint = "");

/// <summary>Produit les représentations textuelles d'une couleur dans tous les formats usuels.</summary>
public static class ColorFormatter
{
    public static string Hex(Rgba c) => c.Hex;

    public static string Hex8(Rgba c) => $"#{c.R8:x2}{c.G8:x2}{c.B8:x2}{c.A8:x2}";

    /// <summary>Notation la plus courte et la plus usuelle pour du CSS : #rrggbb, ou #rrggbbaa si transparente.</summary>
    public static string CssHex(Rgba c) => c.HasAlpha ? Hex8(c) : Hex(c);

    public static string Rgb(Rgba c)
        => c.HasAlpha ? $"rgb({c.R8} {c.G8} {c.B8} / {Alpha(c)})" : $"rgb({c.R8} {c.G8} {c.B8})";

    public static string RgbLegacy(Rgba c)
        => c.HasAlpha ? $"rgba({c.R8}, {c.G8}, {c.B8}, {Alpha(c)})" : $"rgb({c.R8}, {c.G8}, {c.B8})";

    public static string Hsl(Rgba c)
    {
        Colors.Hsl h = ColorMath.ToHsl(c);
        return $"hsl({Hue(h.H)} {N(h.S * 100, 1)}% {N(h.L * 100, 1)}%{AlphaSuffix(c)})";
    }

    public static string HslLegacy(Rgba c)
    {
        Colors.Hsl h = ColorMath.ToHsl(c);
        return c.HasAlpha
            ? $"hsla({Hue(h.H)}, {N(h.S * 100, 1)}%, {N(h.L * 100, 1)}%, {Alpha(c)})"
            : $"hsl({Hue(h.H)}, {N(h.S * 100, 1)}%, {N(h.L * 100, 1)}%)";
    }

    public static string Hsv(Rgba c)
    {
        Colors.Hsv h = ColorMath.ToHsv(c);
        return $"hsv({Hue(h.H)}, {N(h.S * 100, 1)}%, {N(h.V * 100, 1)}%)";
    }

    public static string Hwb(Rgba c)
    {
        Colors.Hwb h = ColorMath.ToHwb(c);
        return $"hwb({Hue(h.H)} {N(h.W * 100, 1)}% {N(h.B * 100, 1)}%{AlphaSuffix(c)})";
    }

    public static string Cmyk(Rgba c)
    {
        Colors.Cmyk k = ColorMath.ToCmyk(c);
        return $"cmyk({N(k.C * 100, 0)}%, {N(k.M * 100, 0)}%, {N(k.Y * 100, 0)}%, {N(k.K * 100, 0)}%)";
    }

    public static string Lab(Rgba c)
    {
        Colors.Lab l = ColorMath.ToLab(c);
        return $"lab({N(l.L, 2)}% {N(l.A, 2)} {N(l.B, 2)}{AlphaSuffix(c)})";
    }

    public static string Lch(Rgba c)
    {
        Colors.Lch l = ColorMath.ToLch(c);
        return $"lch({N(l.L, 2)}% {N(l.C, 2)} {N(l.C < 0.01 ? 0 : l.H, 2)}{AlphaSuffix(c)})";
    }

    public static string Oklab(Rgba c)
    {
        Colors.Lab l = ColorMath.ToOklab(c);
        return $"oklab({N(l.L, 4)} {N(l.A, 4)} {N(l.B, 4)}{AlphaSuffix(c)})";
    }

    public static string Oklch(Rgba c)
    {
        Colors.Lch l = ColorMath.ToOklch(c);
        return $"oklch({N(l.L * 100, 2)}% {N(l.C, 4)} {N(l.C < 0.0005 ? 0 : l.H, 2)}{AlphaSuffix(c)})";
    }

    public static IReadOnlyList<FormattedValue> All(Rgba c)
    {
        (string name, double distance) = CssNamedColors.Nearest(c);
        string nameHint = distance < 0.0005 ? "correspondance exacte" : $"le plus proche, ΔE OK = {N(distance, 3)}";
        int dec = (c.R8 << 16) | (c.G8 << 8) | c.B8;

        return
        [
            new("HEX", Hex(c)),
            new("HEX + alpha", Hex8(c)),
            new("RGB (CSS)", Rgb(c)),
            new("RGB (classique)", RgbLegacy(c)),
            new("HSL (CSS)", Hsl(c)),
            new("HSL (classique)", HslLegacy(c)),
            new("HSV / HSB", Hsv(c)),
            new("HWB", Hwb(c)),
            new("CMYK", Cmyk(c), "conversion naïve, sans profil ICC"),
            new("OKLCH", Oklch(c), "idéal pour créer des nuances"),
            new("OKLab", Oklab(c)),
            new("CIE Lab", Lab(c), "D50, comme en CSS"),
            new("CIE LCH", Lch(c), "D50, comme en CSS"),
            new("Nom CSS", name, nameHint),
            new("Entier décimal", dec.ToString(CultureInfo.InvariantCulture), "0xRRGGBB en base 10"),
            new("ARGB (.NET / Android)", $"0x{c.A8:X2}{c.R8:X2}{c.G8:X2}{c.B8:X2}"),
            new("Vecteur 0-1 (shader)", $"({N(c.R, 3)}, {N(c.G, 3)}, {N(c.B, 3)}, {N(c.A, 3)})"),
        ];
    }

    /// <summary>Nombre invariant, arrondi à <paramref name="decimals"/> décimales, sans zéros inutiles.</summary>
    public static string N(double value, int decimals)
    {
        double r = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
        if (r == 0)
            r = 0; // évite « -0 »

        return r.ToString("0." + new string('#', Math.Max(decimals, 0)), CultureInfo.InvariantCulture);
    }

    /// <summary>Teinte arrondie à 0,1° (359,96° s'affiche 0 et non 360).</summary>
    private static string Hue(double h) => N(Math.Round(h, 1) >= 360 ? 0 : h, 1);

    private static string Alpha(Rgba c) => N(c.A, 3);

    private static string AlphaSuffix(Rgba c) => c.HasAlpha ? $" / {Alpha(c)}" : string.Empty;
}
