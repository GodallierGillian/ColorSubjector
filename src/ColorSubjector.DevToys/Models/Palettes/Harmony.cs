namespace ColorSubjector.Models.Palettes;

/// <summary>A color harmony (complementary, triadic…) built from the base color.</summary>
/// <param name="Name">Localized name of the harmony.</param>
/// <param name="Description">Localized advice on how to use the harmony.</param>
/// <param name="Colors">Colors of the harmony.</param>
public sealed record Harmony(string Name, string Description, IReadOnlyList<Swatch> Colors);
