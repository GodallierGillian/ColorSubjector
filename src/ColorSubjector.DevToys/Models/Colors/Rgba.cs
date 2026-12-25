namespace ColorSubjector.Models.Colors;

/// <summary>
/// sRGB color (gamma-encoded components, 0..1) with an alpha channel (0..1).
/// Values may temporarily leave [0,1] (out-of-gamut color) before a call to <see cref="Clamp"/>.
/// </summary>
/// <param name="R">Red component, 0..1.</param>
/// <param name="G">Green component, 0..1.</param>
/// <param name="B">Blue component, 0..1.</param>
/// <param name="A">Alpha (opacity), 0..1.</param>
public readonly record struct Rgba(double R, double G, double B, double A = 1)
{
    /// <summary>Opaque white.</summary>
    public static readonly Rgba White = new(1, 1, 1);

    /// <summary>Opaque black.</summary>
    public static readonly Rgba Black = new(0, 0, 0);

    /// <summary>Red component rounded to 0..255.</summary>
    public byte R8 => ToByte(R);

    /// <summary>Green component rounded to 0..255.</summary>
    public byte G8 => ToByte(G);

    /// <summary>Blue component rounded to 0..255.</summary>
    public byte B8 => ToByte(B);

    /// <summary>Alpha rounded to 0..255.</summary>
    public byte A8 => ToByte(A);

    /// <summary>True when the color is not fully opaque (at 8-bit precision).</summary>
    public bool HasAlpha => A8 < 255;

    /// <summary>Lowercase <c>#rrggbb</c> notation (alpha ignored).</summary>
    public string Hex => $"#{R8:x2}{G8:x2}{B8:x2}";

    /// <summary>Creates a color from 0..255 components.</summary>
    /// <param name="r">Red, 0..255.</param>
    /// <param name="g">Green, 0..255.</param>
    /// <param name="b">Blue, 0..255.</param>
    /// <param name="a">Alpha, 0..1.</param>
    /// <returns>The corresponding color.</returns>
    public static Rgba FromBytes(int r, int g, int b, double a = 1)
        => new(r / 255d, g / 255d, b / 255d, a);

    /// <summary>Rounds the color to 8-bit precision (what a screen will actually display).</summary>
    /// <returns>The quantized color.</returns>
    public Rgba Quantize() => FromBytes(R8, G8, B8, Math.Round(Math.Clamp(A, 0, 1), 3));

    /// <summary>Clamps every component to [0,1].</summary>
    /// <returns>The clamped color.</returns>
    public Rgba Clamp() => new(Math.Clamp(R, 0, 1), Math.Clamp(G, 0, 1), Math.Clamp(B, 0, 1), Math.Clamp(A, 0, 1));

    /// <summary>Returns a copy of the color with another opacity.</summary>
    /// <param name="a">New alpha, 0..1.</param>
    /// <returns>The new color.</returns>
    public Rgba WithAlpha(double a) => this with { A = a };

    /// <summary>Indicates whether the color can be displayed in sRGB (components within [0,1]).</summary>
    /// <param name="epsilon">Tolerance applied to the bounds.</param>
    /// <returns>True if the color is inside the sRGB gamut.</returns>
    public bool IsInGamut(double epsilon = 1e-6)
        => R >= -epsilon && R <= 1 + epsilon
        && G >= -epsilon && G <= 1 + epsilon
        && B >= -epsilon && B <= 1 + epsilon;

    /// <summary>Composites this (possibly transparent) color over an opaque background.</summary>
    /// <param name="background">Opaque background color.</param>
    /// <returns>The resulting opaque color.</returns>
    public Rgba Over(Rgba background)
        => new(
            R * A + background.R * (1 - A),
            G * A + background.G * (1 - A),
            B * A + background.B * (1 - A),
            1);

    /// <summary>Linear mix in sRGB space (like CSS <c>color-mix(in srgb, …)</c>).</summary>
    /// <param name="other">Color to mix with.</param>
    /// <param name="amountOfOther">Proportion of <paramref name="other"/>, 0..1.</param>
    /// <returns>The mixed color.</returns>
    public Rgba Mix(Rgba other, double amountOfOther)
        => new(
            R + (other.R - R) * amountOfOther,
            G + (other.G - G) * amountOfOther,
            B + (other.B - B) * amountOfOther,
            A + (other.A - A) * amountOfOther);

    /// <summary>Converts a 0..1 component to a byte, rounding to the nearest value.</summary>
    private static byte ToByte(double v) => (byte)Math.Round(Math.Clamp(v, 0, 1) * 255);
}
