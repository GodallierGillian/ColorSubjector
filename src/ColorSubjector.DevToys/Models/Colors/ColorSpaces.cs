namespace ColorSubjector.Models.Colors;

// Representations of a color in the various color spaces handled by the extension.
// Angles are in degrees; S, L, V, W, B, C, M, Y and K are in 0..1.

/// <summary>Color in the HSL space (hue, saturation, lightness).</summary>
public readonly record struct Hsl(double H, double S, double L);

/// <summary>Color in the HSV / HSB space (hue, saturation, value).</summary>
public readonly record struct Hsv(double H, double S, double V);

/// <summary>Color in the HWB space (hue, whiteness, blackness).</summary>
public readonly record struct Hwb(double H, double W, double B);

/// <summary>Color in the (naive, no ICC profile) CMYK space.</summary>
public readonly record struct Cmyk(double C, double M, double Y, double K);

/// <summary>Color in a Lab-like space (CIE Lab or OKLab).</summary>
public readonly record struct Lab(double L, double A, double B);

/// <summary>Color in an LCH-like space (CIE LCH or OKLCH).</summary>
public readonly record struct Lch(double L, double C, double H);
