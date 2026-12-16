namespace ColorSubjector.Colors;

public readonly record struct Hsl(double H, double S, double L);
public readonly record struct Hsv(double H, double S, double V);
public readonly record struct Hwb(double H, double W, double B);
public readonly record struct Cmyk(double C, double M, double Y, double K);
public readonly record struct Lab(double L, double A, double B);
public readonly record struct Lch(double L, double C, double H);

/// <summary>
/// Conversions entre espaces colorimétriques. Les formules et matrices suivent CSS Color Module Level 4
/// (Lab/LCH en D50 avec adaptation de Bradford, OKLab de Björn Ottosson).
/// Angles en degrés, S/L/V/W/B/C/M/Y/K en 0..1.
/// </summary>
public static class ColorMath
{
    // ---------------------------------------------------------------- HSL / HSV / HWB

    public static Hsl ToHsl(Rgba c)
    {
        double max = Math.Max(c.R, Math.Max(c.G, c.B));
        double min = Math.Min(c.R, Math.Min(c.G, c.B));
        double l = (max + min) / 2;
        double d = max - min;
        double s = 0;
        if (d > 1e-12)
        {
            s = l is <= 0 or >= 1 ? 0 : d / (1 - Math.Abs(2 * l - 1));
        }

        return new Hsl(Hue(c, max, d), s, l);
    }

    public static Rgba FromHsl(Hsl hsl, double alpha = 1)
    {
        double s = Math.Clamp(hsl.S, 0, 1), l = Math.Clamp(hsl.L, 0, 1);
        double k(double n) => (n + hsl.H / 30) % 12;
        double a = s * Math.Min(l, 1 - l);
        double f(double n)
        {
            double kn = k(n);
            if (kn < 0) kn += 12;
            return l - a * Math.Max(-1, Math.Min(kn - 3, Math.Min(9 - kn, 1)));
        }

        return new Rgba(f(0), f(8), f(4), alpha);
    }

    public static Hsv ToHsv(Rgba c)
    {
        double max = Math.Max(c.R, Math.Max(c.G, c.B));
        double min = Math.Min(c.R, Math.Min(c.G, c.B));
        double d = max - min;
        return new Hsv(Hue(c, max, d), max <= 0 ? 0 : d / max, max);
    }

    public static Rgba FromHsv(Hsv hsv, double alpha = 1)
    {
        double s = Math.Clamp(hsv.S, 0, 1), v = Math.Clamp(hsv.V, 0, 1);
        double f(double n)
        {
            double k = (n + NormalizeHue(hsv.H) / 60) % 6;
            return v - v * s * Math.Max(0, Math.Min(k, Math.Min(4 - k, 1)));
        }

        return new Rgba(f(5), f(3), f(1), alpha);
    }

    public static Hwb ToHwb(Rgba c)
    {
        Hsv hsv = ToHsv(c);
        return new Hwb(hsv.H, (1 - hsv.S) * hsv.V, 1 - hsv.V);
    }

    public static Rgba FromHwb(Hwb hwb, double alpha = 1)
    {
        double w = Math.Clamp(hwb.W, 0, 1), b = Math.Clamp(hwb.B, 0, 1);
        if (w + b >= 1)
        {
            double gray = w / (w + b);
            return new Rgba(gray, gray, gray, alpha);
        }

        double v = 1 - b;
        double s = v <= 0 ? 0 : 1 - w / v;
        return FromHsv(new Hsv(hwb.H, s, v), alpha);
    }

    // ---------------------------------------------------------------- CMYK (naïf, sans profil ICC)

    public static Cmyk ToCmyk(Rgba c)
    {
        double k = 1 - Math.Max(c.R, Math.Max(c.G, c.B));
        if (k >= 1 - 1e-12)
            return new Cmyk(0, 0, 0, 1);

        return new Cmyk((1 - c.R - k) / (1 - k), (1 - c.G - k) / (1 - k), (1 - c.B - k) / (1 - k), k);
    }

    public static Rgba FromCmyk(Cmyk c, double alpha = 1)
        => new((1 - c.C) * (1 - c.K), (1 - c.M) * (1 - c.K), (1 - c.Y) * (1 - c.K), alpha);

    // ---------------------------------------------------------------- Linéarisation sRGB

    public static double ToLinear(double v)
    {
        double abs = Math.Abs(v);
        double lin = abs <= 0.04045 ? abs / 12.92 : Math.Pow((abs + 0.055) / 1.055, 2.4);
        return Math.CopySign(lin, v);
    }

    public static double FromLinear(double v)
    {
        double abs = Math.Abs(v);
        double gam = abs <= 0.0031308 ? abs * 12.92 : 1.055 * Math.Pow(abs, 1 / 2.4) - 0.055;
        return Math.CopySign(gam, v);
    }

    // ---------------------------------------------------------------- CIE Lab / LCH (D50, comme CSS)

    private static readonly double[] D50White = [0.3457 / 0.3585, 1.0, (1.0 - 0.3457 - 0.3585) / 0.3585];
    private const double LabEpsilon = 216.0 / 24389.0;
    private const double LabKappa = 24389.0 / 27.0;

    public static Lab ToLab(Rgba c)
    {
        double r = ToLinear(c.R), g = ToLinear(c.G), b = ToLinear(c.B);

        // sRGB linéaire -> XYZ D65
        double x65 = 0.41239079926595934 * r + 0.357584339383878 * g + 0.1804807884018343 * b;
        double y65 = 0.21263900587151027 * r + 0.715168678767756 * g + 0.07219231536073371 * b;
        double z65 = 0.01933081871559182 * r + 0.11919477979462598 * g + 0.9505321522496607 * b;

        // Bradford D65 -> D50
        double x = 1.0479298208405488 * x65 + 0.022946793341019088 * y65 - 0.05019222954313557 * z65;
        double y = 0.029627815688159344 * x65 + 0.990434484573249 * y65 - 0.01707382502938514 * z65;
        double z = -0.009243058152591178 * x65 + 0.015055144896577895 * y65 + 0.7518742899580008 * z65;

        double f(double t) => t > LabEpsilon ? Math.Cbrt(t) : (LabKappa * t + 16) / 116;
        double fx = f(x / D50White[0]), fy = f(y / D50White[1]), fz = f(z / D50White[2]);

        return new Lab(116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz));
    }

    public static Rgba FromLab(Lab lab, double alpha = 1)
    {
        double fy = (lab.L + 16) / 116;
        double fx = lab.A / 500 + fy;
        double fz = fy - lab.B / 200;

        double x = (Math.Pow(fx, 3) > LabEpsilon ? Math.Pow(fx, 3) : (116 * fx - 16) / LabKappa) * D50White[0];
        double y = (lab.L > LabKappa * LabEpsilon ? Math.Pow((lab.L + 16) / 116, 3) : lab.L / LabKappa) * D50White[1];
        double z = (Math.Pow(fz, 3) > LabEpsilon ? Math.Pow(fz, 3) : (116 * fz - 16) / LabKappa) * D50White[2];

        // Bradford D50 -> D65
        double x65 = 0.9554734527042182 * x - 0.023098536874261423 * y + 0.0632593086610217 * z;
        double y65 = -0.028369706963208136 * x + 1.0099954580058226 * y + 0.021041398966943008 * z;
        double z65 = 0.012314001688319899 * x - 0.020507696433477912 * y + 1.3303659366080753 * z;

        // XYZ D65 -> sRGB linéaire
        double r = 3.2409699419045226 * x65 - 1.537383177570094 * y65 - 0.4986107602930034 * z65;
        double g = -0.9692436362808796 * x65 + 1.8759675015077202 * y65 + 0.04155505740717559 * z65;
        double b = 0.05563007969699366 * x65 - 0.20397695888897652 * y65 + 1.0569715142428786 * z65;

        return new Rgba(FromLinear(r), FromLinear(g), FromLinear(b), alpha);
    }

    public static Lch ToLch(Rgba c) => LabToLch(ToLab(c));

    public static Rgba FromLch(Lch lch, double alpha = 1) => FromLab(LchToLab(lch), alpha);

    // ---------------------------------------------------------------- OKLab / OKLCH

    public static Lab ToOklab(Rgba c)
    {
        double r = ToLinear(c.R), g = ToLinear(c.G), b = ToLinear(c.B);

        double l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        double m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        double s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);

        return new Lab(
            0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }

    public static Rgba FromOklab(Lab lab, double alpha = 1)
    {
        double l = lab.L + 0.3963377774 * lab.A + 0.2158037573 * lab.B;
        double m = lab.L - 0.1055613458 * lab.A - 0.0638541728 * lab.B;
        double s = lab.L - 0.0894841775 * lab.A - 1.2914855480 * lab.B;
        l = l * l * l;
        m = m * m * m;
        s = s * s * s;

        double r = 4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s;
        double g = -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s;
        double b = -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s;

        return new Rgba(FromLinear(r), FromLinear(g), FromLinear(b), alpha);
    }

    public static Lch ToOklch(Rgba c) => LabToLch(ToOklab(c));

    public static Rgba FromOklch(Lch lch, double alpha = 1) => FromOklab(LchToLab(lch), alpha);

    /// <summary>
    /// Convertit une couleur OKLCH en sRGB en restant dans le gamut affichable :
    /// si la couleur n'existe pas en sRGB, la chroma est réduite (teinte et luminosité conservées).
    /// </summary>
    public static Rgba FromOklchInGamut(double l, double c, double h, double alpha = 1)
    {
        l = Math.Clamp(l, 0, 1);
        c = Math.Max(0, c);
        Rgba candidate = FromOklch(new Lch(l, c, h), alpha);
        if (candidate.IsInGamut(1e-4))
            return candidate.Clamp();

        double lo = 0, hi = c;
        for (int i = 0; i < 24; i++)
        {
            double mid = (lo + hi) / 2;
            if (FromOklch(new Lch(l, mid, h), alpha).IsInGamut(1e-4))
                lo = mid;
            else
                hi = mid;
        }

        return FromOklch(new Lch(l, lo, h), alpha).Clamp();
    }

    /// <summary>Distance perceptuelle (ΔE OK) entre deux couleurs.</summary>
    public static double DeltaEOk(Rgba a, Rgba b)
    {
        Lab x = ToOklab(a), y = ToOklab(b);
        return Math.Sqrt(Math.Pow(x.L - y.L, 2) + Math.Pow(x.A - y.A, 2) + Math.Pow(x.B - y.B, 2));
    }

    // ---------------------------------------------------------------- WCAG

    /// <summary>Luminance relative WCAG 2.x (0 = noir, 1 = blanc).</summary>
    public static double RelativeLuminance(Rgba c)
    {
        Rgba o = c.A < 1 ? c.Over(Rgba.White) : c;
        return 0.2126 * ToLinear(Math.Clamp(o.R, 0, 1))
             + 0.7152 * ToLinear(Math.Clamp(o.G, 0, 1))
             + 0.0722 * ToLinear(Math.Clamp(o.B, 0, 1));
    }

    /// <summary>Ratio de contraste WCAG 2.x, entre 1 et 21.</summary>
    public static double ContrastRatio(Rgba foreground, Rgba background)
    {
        Rgba bg = background.A < 1 ? background.Over(Rgba.White) : background;
        Rgba fg = foreground.A < 1 ? foreground.Over(bg) : foreground;
        double l1 = RelativeLuminance(fg), l2 = RelativeLuminance(bg);
        if (l1 < l2)
            (l1, l2) = (l2, l1);

        return (l1 + 0.05) / (l2 + 0.05);
    }

    /// <summary>Choisit, entre <paramref name="light"/> et <paramref name="dark"/>, le texte le plus lisible sur <paramref name="background"/>.</summary>
    public static Rgba BestTextColor(Rgba background, Rgba? light = null, Rgba? dark = null)
    {
        Rgba l = light ?? Rgba.White, d = dark ?? Rgba.Black;
        return ContrastRatio(l, background) >= ContrastRatio(d, background) ? l : d;
    }

    // ---------------------------------------------------------------- Utilitaires

    public static double NormalizeHue(double h)
    {
        if (double.IsNaN(h))
            return 0;

        h %= 360;
        return h < 0 ? h + 360 : h;
    }

    private static Lch LabToLch(Lab lab)
    {
        double c = Math.Sqrt(lab.A * lab.A + lab.B * lab.B);
        double h = NormalizeHue(Math.Atan2(lab.B, lab.A) * 180 / Math.PI);
        return new Lch(lab.L, c, h);
    }

    private static Lab LchToLab(Lch lch)
    {
        double rad = lch.H * Math.PI / 180;
        return new Lab(lch.L, lch.C * Math.Cos(rad), lch.C * Math.Sin(rad));
    }

    private static double Hue(Rgba c, double max, double d)
    {
        if (d < 1e-12)
            return 0;

        double h;
        if (max == c.R)
            h = (c.G - c.B) / d + (c.G < c.B ? 6 : 0);
        else if (max == c.G)
            h = (c.B - c.R) / d + 2;
        else
            h = (c.R - c.G) / d + 4;

        return NormalizeHue(h * 60);
    }
}
