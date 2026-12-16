namespace ColorSubjector.Colors;

public sealed record Swatch(string Label, Rgba Color, bool IsBase = false, string? Note = null);

public sealed record Harmony(string Name, string Description, IReadOnlyList<Swatch> Colors);

public enum ContrastKind
{
    /// <summary>Texte courant : AA = 4.5, AAA = 7.</summary>
    Text,

    /// <summary>Composant d'interface ou grand texte : 3 suffit.</summary>
    Ui,
}

public sealed record ContrastCheck(string Label, Rgba Foreground, Rgba Background, ContrastKind Kind)
{
    public double Ratio { get; } = ColorMath.ContrastRatio(Foreground, Background);

    public string Grade => Kind switch
    {
        ContrastKind.Ui => Ratio >= 3 ? "OK (≥ 3)" : "Échec",
        _ => Ratio >= 7 ? "AAA" : Ratio >= 4.5 ? "AA" : Ratio >= 3 ? "AA grand texte" : "Échec",
    };

    public bool Passes => Kind == ContrastKind.Ui ? Ratio >= 3 : Ratio >= 4.5;
}

/// <summary>Rôles de couleur d'un thème de site web (clair ou sombre).</summary>
public sealed record WebTheme(
    bool IsDark,
    Rgba Background,
    Rgba Surface,
    Rgba Border,
    Rgba Text,
    Rgba TextMuted,
    Rgba Primary,
    Rgba PrimaryHover,
    Rgba OnPrimary,
    Rgba Secondary,
    Rgba OnSecondary,
    Rgba Accent,
    Rgba OnAccent,
    Rgba Link,
    Rgba Success,
    Rgba Warning,
    Rgba Danger,
    Rgba Info,
    bool PrimaryAdjusted)
{
    public IReadOnlyList<(string Key, string Label, Rgba Color)> Roles =>
    [
        ("bg", "Fond", Background),
        ("surface", "Surface (cartes)", Surface),
        ("border", "Bordure", Border),
        ("text", "Texte", Text),
        ("text-muted", "Texte secondaire", TextMuted),
        ("primary", "Primaire", Primary),
        ("primary-hover", "Primaire (survol)", PrimaryHover),
        ("on-primary", "Texte sur primaire", OnPrimary),
        ("secondary", "Secondaire", Secondary),
        ("on-secondary", "Texte sur secondaire", OnSecondary),
        ("accent", "Accent", Accent),
        ("on-accent", "Texte sur accent", OnAccent),
        ("link", "Lien", Link),
        ("success", "Succès", Success),
        ("warning", "Avertissement", Warning),
        ("danger", "Erreur", Danger),
        ("info", "Information", Info),
    ];

    public IReadOnlyList<ContrastCheck> Checks =>
    [
        new("Texte sur fond", Text, Background, ContrastKind.Text),
        new("Texte secondaire sur fond", TextMuted, Background, ContrastKind.Text),
        new("Texte sur surface", Text, Surface, ContrastKind.Text),
        new("Lien sur fond", Link, Background, ContrastKind.Text),
        new("Texte du bouton primaire", OnPrimary, Primary, ContrastKind.Text),
        new("Texte du bouton secondaire", OnSecondary, Secondary, ContrastKind.Text),
        new("Texte sur accent", OnAccent, Accent, ContrastKind.Text),
        new("Bouton primaire sur fond", Primary, Background, ContrastKind.Ui),
        new("Accent sur fond", Accent, Background, ContrastKind.Ui),
    ];
}

public sealed record Palette(
    Rgba Base,
    IReadOnlyList<Swatch> Scale,
    IReadOnlyList<Swatch> SecondaryScale,
    IReadOnlyList<Swatch> AccentScale,
    IReadOnlyList<Swatch> NeutralScale,
    IReadOnlyList<Swatch> Tints,
    IReadOnlyList<Swatch> Shades,
    IReadOnlyList<Swatch> Tones,
    IReadOnlyList<Harmony> Harmonies,
    bool IsNearlyNeutral,
    WebTheme Light,
    WebTheme Dark);

/// <summary>
/// Génère nuances, variantes, harmonies et une palette web accessible à partir d'une couleur.
/// Les calculs se font en OKLCH : une rotation de teinte ou un changement de luminosité y est perçu de
/// façon homogène, contrairement à HSL (où un jaune et un bleu « à 50 % » n'ont pas du tout la même clarté).
/// </summary>
public static class PaletteGenerator
{
    public static readonly int[] ScaleSteps = [50, 100, 200, 300, 400, 500, 600, 700, 800, 900, 950];

    // Luminosité OKLCH cible de chaque nuance (proche des échelles Tailwind CSS).
    private static readonly double[] TargetLightness = [0.971, 0.936, 0.885, 0.808, 0.704, 0.637, 0.577, 0.505, 0.444, 0.396, 0.282];

    // Proportion de la chroma conservée : faible aux extrêmes pour des teintes claires/sombres naturelles.
    private static readonly double[] ChromaFactor = [0.10, 0.22, 0.42, 0.68, 0.88, 1.0, 1.0, 0.90, 0.78, 0.66, 0.48];

    private const double SecondaryHueShift = 35;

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
            Mixes(baseColor, Rgba.White, "Teinte"),
            Mixes(baseColor, Rgba.Black, "Ombre"),
            Mixes(baseColor, new Rgba(0.5, 0.5, 0.5), "Ton"),
            Harmonies(baseColor),
            neutral,
            BuildTheme(baseColor, secondary, accent, lch, dark: false),
            BuildTheme(baseColor, secondary, accent, lch, dark: true));
    }

    // ---------------------------------------------------------------- Nuances 50 → 950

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

        // On décale la courbe de luminosité pour que l'ancre corresponde exactement à la couleur de base,
        // avec un effet qui s'atténue vers les deux extrémités (50 et 950).
        double delta = lch.L - TargetLightness[anchor];
        double referenceChroma = lch.C / ChromaFactor[anchor];
        int last = TargetLightness.Length - 1;

        var result = new List<Swatch>(ScaleSteps.Length);
        for (int i = 0; i < ScaleSteps.Length; i++)
        {
            if (i == anchor)
            {
                result.Add(new Swatch(ScaleSteps[i].ToString(), baseColor, IsBase: true));
                continue;
            }

            double weight = i < anchor
                ? (anchor == 0 ? 1 : (double)i / anchor)
                : (anchor == last ? 1 : (double)(last - i) / (last - anchor));
            double l = TargetLightness[i] + delta * weight;
            double c = Math.Min(referenceChroma * ChromaFactor[i], 0.37);
            result.Add(new Swatch(ScaleSteps[i].ToString(), ColorMath.FromOklchInGamut(l, c, lch.H).Quantize()));
        }

        return result;
    }

    private static IReadOnlyList<Swatch> NeutralScale(Lch baseLch)
    {
        // Gris légèrement teinté par la couleur de base : plus harmonieux qu'un gris pur.
        double c = Math.Min(baseLch.C * 0.05, 0.012);
        return ScaleSteps
            .Select((step, i) => new Swatch(step.ToString(), ColorMath.FromOklchInGamut(TargetLightness[i], c, baseLch.H).Quantize()))
            .ToList();
    }

    // ---------------------------------------------------------------- Teintes / ombres / tons

    private static IReadOnlyList<Swatch> Mixes(Rgba baseColor, Rgba with, string label)
    {
        var list = new List<Swatch>();
        for (int pct = 10; pct <= 90; pct += 10)
            list.Add(new Swatch($"{label} {pct} %", baseColor.Mix(with, pct / 100d).Quantize()));

        return list;
    }

    // ---------------------------------------------------------------- Harmonies

    private static IReadOnlyList<Harmony> Harmonies(Rgba b)
    {
        Swatch S(string label, double shift) => shift == 0
            ? new Swatch(label, b, IsBase: true)
            : new Swatch(label, Rotate(b, shift));

        IReadOnlyList<Swatch> scale = Scale(b);

        return
        [
            new Harmony(
                "Complémentaire",
                "Teinte opposée sur le cercle chromatique : contraste maximal, idéal pour un bouton d'appel à l'action.",
                [S("Base", 0), S("+180°", 180)]),
            new Harmony(
                "Complémentaires adjacentes",
                "Les deux voisines de la complémentaire : contrasté mais plus doux et plus facile à équilibrer.",
                [S("+150°", 150), S("Base", 0), S("+210°", 210)]),
            new Harmony(
                "Analogues",
                "Teintes voisines : rendu harmonieux et calme, bon pour les dégradés et les fonds.",
                [S("−60°", -60), S("−30°", -30), S("Base", 0), S("+30°", 30), S("+60°", 60)]),
            new Harmony(
                "Triadique",
                "Trois teintes à 120° : vivant et équilibré ; gardez-en une dominante.",
                [S("Base", 0), S("+120°", 120), S("+240°", 240)]),
            new Harmony(
                "Tétradique (rectangle)",
                "Deux paires complémentaires : très riche, à doser (une couleur principale, les autres en touches).",
                [S("Base", 0), S("+60°", 60), S("+180°", 180), S("+240°", 240)]),
            new Harmony(
                "Carré",
                "Quatre teintes à 90° : palette ludique et colorée.",
                [S("Base", 0), S("+90°", 90), S("+180°", 180), S("+270°", 270)]),
            new Harmony(
                "Monochrome",
                "Une seule teinte à plusieurs luminosités : élégant et toujours cohérent.",
                [scale[1], scale[3], scale.First(s => s.IsBase) with { Label = "Base" }, scale[7], scale[9]]),
        ];
    }

    /// <summary>Fait tourner la teinte en OKLCH en conservant luminosité et chroma (ramenée dans le gamut sRGB).</summary>
    public static Rgba Rotate(Rgba color, double degrees, double chromaFactor = 1)
    {
        Lch lch = ColorMath.ToOklch(color);
        return ColorMath.FromOklchInGamut(lch.L, lch.C * chromaFactor, ColorMath.NormalizeHue(lch.H + degrees)).Quantize();
    }

    private static Rgba AccentFor(Lch lch)
    {
        double l = Math.Clamp(lch.L, 0.62, 0.78);
        double c = Math.Max(lch.C, 0.13);
        return ColorMath.FromOklchInGamut(l, c, ColorMath.NormalizeHue(lch.H + 180)).Quantize();
    }

    // ---------------------------------------------------------------- Palette web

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

        // En thème clair on assombrit si besoin, en thème sombre on éclaircit.
        bool lighter = dark;

        // Le bouton primaire doit se distinguer du fond (3:1, critère WCAG 1.4.11).
        Rgba themedPrimary = EnsureContrast(primary, bg, 3, lighter);
        bool adjusted = themedPrimary != primary;
        Rgba hover = ShiftLightness(themedPrimary, dark ? 0.06 : -0.06);
        Rgba onPrimary = ColorMath.BestTextColor(themedPrimary, Rgba.White, Oklch(0.18, Math.Min(c * 0.1, 0.02), h));

        Rgba themedSecondary = EnsureContrast(secondary, bg, 3, lighter);
        Rgba onSecondary = ColorMath.BestTextColor(themedSecondary, Rgba.White, Oklch(0.18, Math.Min(c * 0.1, 0.02), h));

        Rgba themedAccent = EnsureContrast(accent, bg, 3, lighter);
        Rgba onAccent = ColorMath.BestTextColor(themedAccent, Rgba.White, Oklch(0.18, 0.02, ColorMath.ToOklch(themedAccent).H));

        // Les liens sont du texte : 4.5:1.
        Rgba link = EnsureContrast(primary, bg, 4.5, lighter);

        double semanticL = dark ? 0.72 : 0.56;
        Rgba Semantic(double hue) => EnsureContrast(Oklch(semanticL, 0.16, hue), bg, 3, lighter);

        return new WebTheme(
            dark,
            bg, surface, border, text, muted,
            themedPrimary, hover, onPrimary,
            themedSecondary, onSecondary,
            themedAccent, onAccent,
            link,
            Semantic(150), Semantic(75), Semantic(27), Semantic(245),
            adjusted);
    }

    /// <summary>
    /// Modifie la luminosité OKLCH (teinte et chroma conservées) jusqu'à atteindre le ratio de contraste demandé.
    /// </summary>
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

    private static Rgba ShiftLightness(Rgba color, double delta)
    {
        Lch lch = ColorMath.ToOklch(color);
        return ColorMath.FromOklchInGamut(lch.L + delta, lch.C, lch.H).Quantize();
    }

    private static Rgba Oklch(double l, double c, double h) => ColorMath.FromOklchInGamut(l, c, h).Quantize();
}
