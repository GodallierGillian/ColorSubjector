using ColorSubjector.Models.Colors;

namespace ColorSubjector.Models.Palettes;

/// <summary>Everything generated from a base color: scales, variants, harmonies and website themes.</summary>
/// <param name="Base">Opaque base color.</param>
/// <param name="Scale">50 → 950 scale of the base color.</param>
/// <param name="SecondaryScale">50 → 950 scale of the secondary color (analogous, +35°).</param>
/// <param name="AccentScale">50 → 950 scale of the accent color (complementary).</param>
/// <param name="NeutralScale">Grays slightly tinted with the base hue.</param>
/// <param name="Tints">Mixes with white, 10 % to 90 %.</param>
/// <param name="Shades">Mixes with black, 10 % to 90 %.</param>
/// <param name="Tones">Mixes with gray, 10 % to 90 %.</param>
/// <param name="Harmonies">Color harmonies.</param>
/// <param name="IsNearlyNeutral">True if the base color is almost gray (harmonies are then not very meaningful).</param>
/// <param name="Light">Light website theme.</param>
/// <param name="Dark">Dark website theme.</param>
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
