namespace ColorSubjector.Colors;

/// <summary>
/// Couleur sRGB (composantes encodées gamma, 0..1) avec canal alpha (0..1).
/// Les valeurs peuvent temporairement sortir de [0,1] (couleur hors gamut) avant un <see cref="Clamp"/>.
/// </summary>
public readonly record struct Rgba(double R, double G, double B, double A = 1)
{
    public byte R8 => ToByte(R);
    public byte G8 => ToByte(G);
    public byte B8 => ToByte(B);
    public byte A8 => ToByte(A);

    public bool HasAlpha => A8 < 255;

    public static Rgba FromBytes(int r, int g, int b, double a = 1)
        => new(r / 255d, g / 255d, b / 255d, a);

    /// <summary>Arrondit la couleur à la précision 8 bits (ce qu'affichera réellement un écran).</summary>
    public Rgba Quantize() => FromBytes(R8, G8, B8, Math.Round(Math.Clamp(A, 0, 1), 3));

    public Rgba Clamp() => new(Math.Clamp(R, 0, 1), Math.Clamp(G, 0, 1), Math.Clamp(B, 0, 1), Math.Clamp(A, 0, 1));

    public Rgba WithAlpha(double a) => this with { A = a };

    public bool IsInGamut(double epsilon = 1e-6)
        => R >= -epsilon && R <= 1 + epsilon
        && G >= -epsilon && G <= 1 + epsilon
        && B >= -epsilon && B <= 1 + epsilon;

    /// <summary>Compose la couleur (si transparente) sur un fond opaque.</summary>
    public Rgba Over(Rgba background)
        => new(
            R * A + background.R * (1 - A),
            G * A + background.G * (1 - A),
            B * A + background.B * (1 - A),
            1);

    /// <summary>Mélange linéaire en sRGB (comme color-mix(in srgb, ...)).</summary>
    public Rgba Mix(Rgba other, double amountOfOther)
        => new(
            R + (other.R - R) * amountOfOther,
            G + (other.G - G) * amountOfOther,
            B + (other.B - B) * amountOfOther,
            A + (other.A - A) * amountOfOther);

    public string Hex => $"#{R8:x2}{G8:x2}{B8:x2}";

    public static readonly Rgba White = new(1, 1, 1);
    public static readonly Rgba Black = new(0, 0, 0);

    private static byte ToByte(double v) => (byte)Math.Round(Math.Clamp(v, 0, 1) * 255);
}
