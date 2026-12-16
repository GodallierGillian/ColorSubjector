using System.Globalization;
using System.Text.RegularExpressions;

namespace ColorSubjector.Colors;

/// <summary>
/// Analyse une couleur saisie dans n'importe quel format courant :
/// <list type="bullet">
/// <item>#rgb, #rgba, #rrggbb, #rrggbbaa (avec ou sans #), 0xRRGGBB, 0xAARRGGBB</item>
/// <item>rgb()/rgba(), hsl()/hsla(), hsv()/hsb(), hwb(), cmyk()/device-cmyk(), lab(), lch(), oklab(), oklch()
/// (syntaxes CSS avec virgules ou espaces, pourcentages, unités d'angle, alpha après « / »)</item>
/// <item>les 148 noms CSS (+ transparent)</item>
/// <item>des triplets nus : « 255, 128, 0 » ou « 255 128 0 »</item>
/// </list>
/// </summary>
public static partial class ColorParser
{
    public static bool TryParse(string? input, out Rgba color) => TryParse(input, strict: false, out color);

    /// <param name="strict">
    /// Si vrai, n'accepte que les notations sans ambiguïté (#hex et fonctions CSS) : utilisé pour la
    /// détection automatique depuis le presse-papiers, afin de ne pas prendre « tan » ou « 123456 » pour une couleur.
    /// </param>
    public static bool TryParse(string? input, bool strict, out Rgba color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        string s = input.Trim().TrimEnd(';').Trim().ToLowerInvariant();
        if (s.Length == 0 || s.Length > 200)
            return false;

        try
        {
            if (!strict && CssNamedColors.TryGet(s, out color))
                return true;

            if (TryParseHex(s, strict, out color))
                return true;

            Match fn = FunctionRegex().Match(s);
            if (fn.Success)
                return TryParseFunction(fn.Groups["name"].Value, fn.Groups["args"].Value, out color);

            if (!strict)
                return TryParseBareTriplet(s, out color);
        }
        catch (FormatException)
        {
        }
        catch (OverflowException)
        {
        }

        color = default;
        return false;
    }

    // ---------------------------------------------------------------- Hexadécimal

    private static bool TryParseHex(string s, bool strict, out Rgba color)
    {
        color = default;

        if (s.StartsWith("0x", StringComparison.Ordinal))
        {
            string h = s[2..];
            if (!IsHex(h))
                return false;

            if (h.Length == 6)
            {
                color = Rgba.FromBytes(Hex2(h, 0), Hex2(h, 2), Hex2(h, 4));
                return true;
            }

            if (h.Length == 8)
            {
                // Convention Android / .NET / WinUI : 0xAARRGGBB
                color = Rgba.FromBytes(Hex2(h, 2), Hex2(h, 4), Hex2(h, 6), Hex2(h, 0) / 255d);
                return true;
            }

            return false;
        }

        bool hasHash = s.StartsWith('#');
        if (strict && !hasHash)
            return false;

        string hex = hasHash ? s[1..] : s;
        if (!IsHex(hex))
            return false;

        switch (hex.Length)
        {
            case 3:
                color = Rgba.FromBytes(Hex1(hex[0]), Hex1(hex[1]), Hex1(hex[2]));
                return true;
            case 4:
                color = Rgba.FromBytes(Hex1(hex[0]), Hex1(hex[1]), Hex1(hex[2]), Hex1(hex[3]) / 255d);
                return true;
            case 6:
                color = Rgba.FromBytes(Hex2(hex, 0), Hex2(hex, 2), Hex2(hex, 4));
                return true;
            case 8:
                color = Rgba.FromBytes(Hex2(hex, 0), Hex2(hex, 2), Hex2(hex, 4), Hex2(hex, 6) / 255d);
                return true;
            default:
                return false;
        }
    }

    private static bool IsHex(string s) => s.Length > 0 && s.All(Uri.IsHexDigit);

    private static int Hex1(char c) => Convert.ToInt32(new string(c, 2), 16);

    private static int Hex2(string s, int index) => Convert.ToInt32(s.Substring(index, 2), 16);

    // ---------------------------------------------------------------- Fonctions CSS

    private static bool TryParseFunction(string name, string args, out Rgba color)
    {
        color = default;
        bool isCmyk = name is "cmyk" or "device-cmyk";
        (List<string> parts, string? alphaToken) = SplitArguments(args, legacyAlpha: !isCmyk);
        double alpha = alphaToken is null ? 1 : ParseAlpha(alphaToken);

        switch (name)
        {
            case "rgb":
            case "rgba":
                if (parts.Count != 3)
                    return false;

                color = new Rgba(Channel255(parts[0]), Channel255(parts[1]), Channel255(parts[2]), alpha);
                return true;

            case "hsl":
            case "hsla":
            {
                if (parts.Count != 3)
                    return false;

                (double s, double l) = TwoPercents(parts[1], parts[2]);
                color = ColorMath.FromHsl(new Hsl(Angle(parts[0]), s, l), alpha);
                return true;
            }

            case "hsv":
            case "hsva":
            case "hsb":
            case "hsba":
            {
                if (parts.Count != 3)
                    return false;

                (double s, double v) = TwoPercents(parts[1], parts[2]);
                color = ColorMath.FromHsv(new Hsv(Angle(parts[0]), s, v), alpha);
                return true;
            }

            case "hwb":
            {
                if (parts.Count != 3)
                    return false;

                (double w, double b) = TwoPercents(parts[1], parts[2]);
                color = ColorMath.FromHwb(new Hwb(Angle(parts[0]), w, b), alpha);
                return true;
            }

            case "cmyk":
            case "device-cmyk":
            {
                if (parts.Count is not (4 or 5))
                    return false;

                if (parts.Count == 5 && alphaToken is null)
                    alpha = ParseAlpha(parts[4]);

                bool fractions = parts.Take(4).All(p => !p.EndsWith('%') && Number(p) <= 1);
                double c(string p) => p.EndsWith('%') ? Number(p) / 100 : fractions ? Number(p) : Number(p) / 100;
                color = ColorMath.FromCmyk(new Cmyk(c(parts[0]), c(parts[1]), c(parts[2]), c(parts[3])), alpha).Clamp();
                return true;
            }

            case "lab":
                if (parts.Count != 3)
                    return false;

                color = ColorMath.FromLab(
                    new Lab(Scaled(parts[0], 100), Scaled(parts[1], 125), Scaled(parts[2], 125)),
                    alpha).Clamp();
                return true;

            case "lch":
                if (parts.Count != 3)
                    return false;

                color = ColorMath.FromLch(
                    new Lch(Scaled(parts[0], 100), Scaled(parts[1], 150), Angle(parts[2])),
                    alpha).Clamp();
                return true;

            case "oklab":
                if (parts.Count != 3)
                    return false;

                color = ColorMath.FromOklab(
                    new Lab(Scaled(parts[0], 1), Scaled(parts[1], 0.4), Scaled(parts[2], 0.4)),
                    alpha).Clamp();
                return true;

            case "oklch":
                if (parts.Count != 3)
                    return false;

                color = ColorMath.FromOklch(
                    new Lch(Scaled(parts[0], 1), Scaled(parts[1], 0.4), Angle(parts[2])),
                    alpha).Clamp();
                return true;

            default:
                return false;
        }
    }

    /// <summary>Découpe « a, b, c / d » ou « a b c / d » ou « a, b, c, d » (alpha en 4e position, sauf pour CMYK).</summary>
    private static (List<string> Parts, string? Alpha) SplitArguments(string args, bool legacyAlpha)
    {
        string? alpha = null;
        int slash = args.IndexOf('/');
        if (slash >= 0)
        {
            alpha = args[(slash + 1)..].Trim();
            args = args[..slash];
        }

        List<string> parts = args
            .Split([',', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        // Syntaxe historique rgba(r, g, b, a) / hsla(h, s, l, a)
        if (legacyAlpha && alpha is null && parts.Count == 4)
        {
            alpha = parts[3];
            parts.RemoveAt(3);
        }

        return (parts, alpha);
    }

    private static bool TryParseBareTriplet(string s, out Rgba color)
    {
        color = default;
        string[] parts = s.Split([',', ' ', ';', '\t'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length is not (3 or 4))
            return false;

        double[] values = new double[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            if (!double.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]))
                return false;
        }

        // « 0.2, 0.5, 1 » => composantes normalisées 0..1 ; sinon 0..255.
        bool normalized = values.Take(3).All(v => v is >= 0 and <= 1) && values.Take(3).Any(v => v % 1 != 0);
        double scale = normalized ? 1 : 255;
        double a = parts.Length == 4 ? (values[3] > 1 ? values[3] / 255 : values[3]) : 1;
        color = new Rgba(values[0] / scale, values[1] / scale, values[2] / scale, a).Clamp();
        return true;
    }

    // ---------------------------------------------------------------- Valeurs

    private static double Number(string token)
    {
        if (token == "none")
            return 0;

        string t = token.TrimEnd('%');
        return double.Parse(t, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    /// <summary>Valeur 0..255 ou pourcentage, renvoyée en 0..1.</summary>
    private static double Channel255(string token)
        => Math.Clamp(token.EndsWith('%') ? Number(token) / 100 : Number(token) / 255, 0, 1);

    private static double ParseAlpha(string token)
        => Math.Clamp(token.EndsWith('%') ? Number(token) / 100 : Number(token), 0, 1);

    /// <summary>Valeur absolue, ou pourcentage de <paramref name="percentReference"/>.</summary>
    private static double Scaled(string token, double percentReference)
        => token.EndsWith('%') ? Number(token) / 100 * percentReference : Number(token);

    /// <summary>
    /// Deux composantes de type pourcentage (S/L, S/V, W/B). « 50% » et « 50 » valent 0.5 (comme en CSS) ;
    /// « 0.5 » est aussi accepté si les deux valeurs sont ≤ 1 sans signe %.
    /// </summary>
    private static (double, double) TwoPercents(string a, string b)
    {
        bool fractions = !a.EndsWith('%') && !b.EndsWith('%') && Number(a) <= 1 && Number(b) <= 1
                         && (a.Contains('.') || b.Contains('.'));
        double conv(string t) => fractions ? Number(t) : Number(t) / 100;
        return (Math.Clamp(conv(a), 0, 1), Math.Clamp(conv(b), 0, 1));
    }

    private static double Angle(string token)
    {
        if (token == "none")
            return 0;

        Match m = AngleRegex().Match(token);
        if (!m.Success)
            throw new FormatException();

        double v = double.Parse(m.Groups["v"].Value, NumberStyles.Float, CultureInfo.InvariantCulture);
        return ColorMath.NormalizeHue(m.Groups["u"].Value switch
        {
            "rad" => v * 180 / Math.PI,
            "grad" => v * 0.9,
            "turn" => v * 360,
            _ => v,
        });
    }

    [GeneratedRegex(@"^(?<name>[a-z\-]+)\s*\((?<args>[^()]*)\)$")]
    private static partial Regex FunctionRegex();

    [GeneratedRegex(@"^(?<v>[+\-]?(\d+\.?\d*|\.\d+)(e[+\-]?\d+)?)(?<u>deg|rad|grad|turn)?$")]
    private static partial Regex AngleRegex();
}
