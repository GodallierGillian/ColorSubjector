using System.Globalization;
using ColorSubjector.Core.Colors;
using ColorSubjector.Models;
using ColorSubjector.Models.Colors;
using ColorSubjector.Models.Palettes;
using ColorSubjector.Resources;

namespace ColorSubjector.Core.Palettes;

/// <summary>
/// Generates scales, variants, harmonies and an accessible website palette from a color.
/// Computations are done in OKLCH: a hue rotation or a lightness change is perceived uniformly there,
/// unlike HSL (where a yellow and a blue "at 50 %" do not have the same perceived lightness at all).
/// </summary>
public static class PaletteGenerator
{
    /// <summary>Steps of the Tailwind-like scale.</summary>
    public static readonly int[] ScaleSteps = [50, 100, 200, 300, 400, 500, 600, 700, 800, 900, 950];

    // Target OKLCH lightness of each step (close to the Tailwind CSS scales).
    private static readonly double[] TargetLightness = [0.971, 0.936, 0.885, 0.808, 0.704, 0.637, 0.577, 0.505, 0.444, 0.396, 0.282];

    // Proportion of the chroma kept at each step: low at both ends for natural light / dark shades.
    private static readonly double[] ChromaFactor = [0.10, 0.22, 0.42, 0.68, 0.88, 1.0, 1.0, 0.90, 0.78, 0.66, 0.48];

    // Hue shift of the secondary color (analogous).
    private const double SecondaryHueShift = 35;

    /// <summary>Generates the complete palette of a color.</summary>
    /// <param name="input">Base color (its alpha is ignored).</param>
    /// <returns>Scales, variants, harmonies and light / dark website themes.</returns>
    public static Palette Generate(Rgba input)
    {
        Rgba baseColor = input.WithAlpha(1).Quantize();
        Lch lch = ColorMath.ToOklch(baseColor);
        bool neutral = lch.C < 0.03;

        Rgba secondary = Rotate(baseColor, SecondaryHueShift, chromaFactor: 0.85);
        Rgba accent = AccentFor(lch);

        return new Palette(
            baseColor,
            Scale(baseColor),
            Scale(secondary),
            Scale(accent),
            NeutralScale(lch),
            Mixes(baseColor, Rgba.White, Strings.SwatchTint),
            Mixes(baseColor, Rgba.Black, Strings.SwatchShade),
            Mixes(baseColor, new Rgba(0.5, 0.5, 0.5), Strings.SwatchTone),
            Harmonies(baseColor),
            neutral,
            BuildTheme(baseColor, secondary, accent, lch, dark: false),
            BuildTheme(baseColor, secondary, accent, lch, dark: true));
    }

    // ---------------------------------------------------------------- 50 → 950 scale

    /// <summary>
    /// Builds a 50 → 950 scale around a color: the step whose target lightness is the closest
    /// to the color becomes the color itself, and the other steps are adjusted around it.
    /// </summary>
    /// <param name="baseColor">Color around which the scale is built.</param>
    /// <returns>The 11 steps of the scale; the step equal to the base color is flagged.</returns>
    public static IReadOnlyList<Swatch> Scale(Rgba baseColor)
    {
        baseColor = baseColor.WithAlpha(1).Quantize();
        Lch lch = ColorMath.ToOklch(baseColor);

        int anchor = 0;
        for (int i = 1; i < TargetLightness.Length; i++)
        {
            if (Math.Abs(TargetLightness[i] - lch.L) < Math.Abs(TargetLightness[anchor] - lch.L))
                anchor = i;
        }

        // The lightness curve is shifted so that the anchor exactly matches the base color,
        // with an effect that fades out toward both ends (50 and 950).
        double delta = lch.L - TargetLightness[anchor];
        double referenceChroma = lch.C / ChromaFactor[anchor];
        int last = TargetLightness.Length - 1;

        var result = new List<Swatch>(ScaleSteps.Length);
        for (int i = 0; i < ScaleSteps.Length; i++)
        {
            string label = ScaleSteps[i].ToString(CultureInfo.InvariantCulture);
            if (i == anchor)
            {
                result.Add(new Swatch(label, baseColor, IsBase: true));
                continue;
            }

            double weight = i < anchor
                ? (anchor == 0 ? 1 : (double)i / anchor)
                : (anchor == last ? 1 : (double)(last - i) / (last - anchor));
            double l = TargetLightness[i] + delta * weight;
            double c = Math.Min(referenceChroma * ChromaFactor[i], 0.37);
            result.Add(new Swatch(label, ColorMath.FromOklchInGamut(l, c, lch.H).Quantize()));
        }

        return result;
    }

    /// <summary>Builds a gray scale slightly tinted with the base hue (more harmonious than pure gray).</summary>
    private static IReadOnlyList<Swatch> NeutralScale(Lch baseLch)
    {
        double c = Math.Min(baseLch.C * 0.05, 0.012);
        return ScaleSteps
            .Select((step, i) => new Swatch(
                step.ToString(CultureInfo.InvariantCulture),
                ColorMath.FromOklchInGamut(TargetLightness[i], c, baseLch.H).Quantize()))
            .ToList();
    }

    // ---------------------------------------------------------------- Tints / shades / tones

    /// <summary>Mixes the base color with another color from 10 % to 90 %.</summary>
    /// <param name="baseColor">Base color.</param>
    /// <param name="with">Color mixed in (white, black or gray).</param>
    /// <param name="labelFormat">Localized label format, {0} being the percentage.</param>
    private static IReadOnlyList<Swatch> Mixes(Rgba baseColor, Rgba with, string labelFormat)
    {
        var list = new List<Swatch>();
        for (int pct = 10; pct <= 90; pct += 10)
        {
            list.Add(new Swatch(
                string.Format(CultureInfo.CurrentCulture, labelFormat, pct),
                baseColor.Mix(with, pct / 100d).Quantize()));
        }

        return list;
    }

    // ---------------------------------------------------------------- Harmonies

    /// <summary>Builds the classic color harmonies of a color, by hue rotation in OKLCH.</summary>
    private static IReadOnlyList<Harmony> Harmonies(Rgba b)
    {
        Swatch S(string label, double shift) => shift == 0
            ? new Swatch(label, b, IsBase: true)
            : new Swatch(label, Rotate(b, shift));

        string baseLabel = Strings.SwatchBase;
        IReadOnlyList<Swatch> scale = Scale(b);

        return
        [
            new Harmony(
                Strings.HarmonyComplementary,
                Strings.HarmonyComplementaryDescription,
                [S(baseLabel, 0), S("+180°", 180)]),
            new Harmony(
                Strings.HarmonySplitComplementary,
                Strings.HarmonySplitComplementaryDescription,
                [S("+150°", 150), S(baseLabel, 0), S("+210°", 210)]),
            new Harmony(
                Strings.HarmonyAnalogous,
                Strings.HarmonyAnalogousDescription,
                [S("−60°", -60), S("−30°", -30), S(baseLabel, 0), S("+30°", 30), S("+60°", 60)]),
            new Harmony(
                Strings.HarmonyTriadic,
                Strings.HarmonyTriadicDescription,
                [S(baseLabel, 0), S("+120°", 120), S("+240°", 240)]),
            new Harmony(
                Strings.HarmonyTetradic,
                Strings.HarmonyTetradicDescription,
                [S(baseLabel, 0), S("+60°", 60), S("+180°", 180), S("+240°", 240)]),
            new Harmony(
                Strings.HarmonySquare,
                Strings.HarmonySquareDescription,
                [S(baseLabel, 0), S("+90°", 90), S("+180°", 180), S("+270°", 270)]),
            new Harmony(
                Strings.HarmonyMonochrome,
                Strings.HarmonyMonochromeDescription,
                [scale[1], scale[3], scale.First(s => s.IsBase) with { Label = baseLabel }, scale[7], scale[9]]),
        ];
    }

    /// <summary>Rotates the hue in OKLCH while keeping lightness and chroma (brought back into the sRGB gamut).</summary>
    /// <param name="color">Color to rotate.</param>
    /// <param name="degrees">Rotation angle, in degrees.</param>
    /// <param name="chromaFactor">Multiplier applied to the chroma.</param>
    /// <returns>The rotated, quantized color.</returns>
    public static Rgba Rotate(Rgba color, double degrees, double chromaFactor = 1)
    {
        Lch lch = ColorMath.ToOklch(color);
        return ColorMath.FromOklchInGamut(lch.L, lch.C * chromaFactor, ColorMath.NormalizeHue(lch.H + degrees)).Quantize();
    }

    /// <summary>Accent color: complementary hue, with a lightness and chroma that make it stand out.</summary>
    private static Rgba AccentFor(Lch lch)
    {
        double l = Math.Clamp(lch.L, 0.62, 0.78);
        double c = Math.Max(lch.C, 0.13);
        return ColorMath.FromOklchInGamut(l, c, ColorMath.NormalizeHue(lch.H + 180)).Quantize();
    }

    // ---------------------------------------------------------------- Website palette

    /// <summary>Builds the color roles of a light or dark website theme, adjusted to meet WCAG contrasts.</summary>
    private static WebTheme BuildTheme(Rgba primary, Rgba secondary, Rgba accent, Lch lch, bool dark)
    {
        double h = lch.H;
        double c = lch.C;

        Rgba bg, surface, border, text, muted;
        if (!dark)
        {
            bg = Oklch(0.99, Math.Min(c * 0.04, 0.006), h);
            surface = Oklch(0.965, Math.Min(c * 0.08, 0.012), h);
            border = Oklch(0.90, Math.Min(c * 0.12, 0.02), h);
            text = Oklch(0.22, Math.Min(c * 0.15, 0.03), h);
            muted = Oklch(0.48, Math.Min(c * 0.12, 0.025), h);
        }
        else
        {
            bg = Oklch(0.18, Math.Min(c * 0.06, 0.012), h);
            surface = Oklch(0.235, Math.Min(c * 0.08, 0.016), h);
            border = Oklch(0.33, Math.Min(c * 0.10, 0.02), h);
            text = Oklch(0.96, Math.Min(c * 0.04, 0.01), h);
            muted = Oklch(0.76, Math.Min(c * 0.06, 0.015), h);
        }

        // Light theme: colors are darkened if needed; dark theme: they are lightened.
        bool lighter = dark;

        // The primary button must stand out from the background (3:1, WCAG criterion 1.4.11).
        Rgba themedPrimary = EnsureContrast(primary, bg, 3, lighter);
        bool adjusted = themedPrimary != primary;
        Rgba hover = ShiftLightness(themedPrimary, dark ? 0.06 : -0.06);
        Rgba onPrimary = ColorMath.BestTextColor(themedPrimary, Rgba.White, Oklch(0.18, Math.Min(c * 0.1, 0.02), h));

        Rgba themedSecondary = EnsureContrast(secondary, bg, 3, lighter);
        Rgba onSecondary = ColorMath.BestTextColor(themedSecondary, Rgba.White, Oklch(0.18, Math.Min(c * 0.1, 0.02), h));

        Rgba themedAccent = EnsureContrast(accent, bg, 3, lighter);
        Rgba onAccent = ColorMath.BestTextColor(themedAccent, Rgba.White, Oklch(0.18, 0.02, ColorMath.ToOklch(themedAccent).H));

        // Links are text: 4.5:1.
        Rgba link = EnsureContrast(primary, bg, 4.5, lighter);

        double semanticL = dark ? 0.72 : 0.56;
        Rgba Semantic(double hue) => EnsureContrast(Oklch(semanticL, 0.16, hue), bg, 3, lighter);

        var theme = new WebTheme(
            dark,
            bg, surface, border, text, muted,
            themedPrimary, hover, onPrimary,
            themedSecondary, onSecondary,
            themedAccent, onAccent,
            link,
            Semantic(150), Semantic(75), Semantic(27), Semantic(245),
            adjusted);

        return theme with { Checks = BuildChecks(theme) };
    }

    /// <summary>Lists the WCAG checks of the main color pairs of a theme.</summary>
    private static IReadOnlyList<ContrastCheck> BuildChecks(WebTheme t)
    {
        ContrastCheck Check(string label, Rgba fg, Rgba bg, ContrastKind kind)
            => new(label, fg, bg, kind, ColorMath.ContrastRatio(fg, bg));

        return
        [
            Check(Strings.CheckTextOnBackground, t.Text, t.Background, ContrastKind.Text),
            Check(Strings.CheckMutedTextOnBackground, t.TextMuted, t.Background, ContrastKind.Text),
            Check(Strings.CheckTextOnSurface, t.Text, t.Surface, ContrastKind.Text),
            Check(Strings.CheckLinkOnBackground, t.Link, t.Background, ContrastKind.Text),
            Check(Strings.CheckPrimaryButtonText, t.OnPrimary, t.Primary, ContrastKind.Text),
            Check(Strings.CheckSecondaryButtonText, t.OnSecondary, t.Secondary, ContrastKind.Text),
            Check(Strings.CheckTextOnAccent, t.OnAccent, t.Accent, ContrastKind.Text),
            Check(Strings.CheckPrimaryOnBackground, t.Primary, t.Background, ContrastKind.Ui),
            Check(Strings.CheckAccentOnBackground, t.Accent, t.Background, ContrastKind.Ui),
        ];
    }

    /// <summary>
    /// Changes the OKLCH lightness (hue and chroma preserved) until the requested contrast ratio is reached.
    /// </summary>
    /// <param name="color">Color to adjust.</param>
    /// <param name="background">Background against which the contrast is measured.</param>
    /// <param name="target">Minimum contrast ratio.</param>
    /// <param name="lighter">True to lighten the color, false to darken it.</param>
    /// <returns>The adjusted color (or white / black if the target cannot be reached).</returns>
    public static Rgba EnsureContrast(Rgba color, Rgba background, double target, bool lighter)
    {
        if (ColorMath.ContrastRatio(color, background) >= target)
            return color;

        Lch lch = ColorMath.ToOklch(color);
        for (double l = lch.L; l is >= 0 and <= 1; l += lighter ? 0.005 : -0.005)
        {
            Rgba candidate = ColorMath.FromOklchInGamut(l, lch.C, lch.H).Quantize();
            if (ColorMath.ContrastRatio(candidate, background) >= target)
                return candidate;
        }

        return lighter ? Rgba.White : Rgba.Black;
    }

    /// <summary>Shifts the OKLCH lightness of a color by <paramref name="delta"/>.</summary>
    private static Rgba ShiftLightness(Rgba color, double delta)
    {
        Lch lch = ColorMath.ToOklch(color);
        return ColorMath.FromOklchInGamut(lch.L + delta, lch.C, lch.H).Quantize();
    }

    /// <summary>Creates a displayable, quantized color from OKLCH coordinates.</summary>
    private static Rgba Oklch(double l, double c, double h) => ColorMath.FromOklchInGamut(l, c, h).Quantize();
}
