using ColorSubjector.Resources;

namespace ColorSubjector.Models.Colors;

/// <summary>Result of a WCAG 2.x contrast check between two colors of a theme.</summary>
/// <param name="Label">Localized description of the checked pair (e.g. "Text on background").</param>
/// <param name="Foreground">Foreground (text or component) color.</param>
/// <param name="Background">Background color.</param>
/// <param name="Kind">Kind of element, which sets the threshold.</param>
/// <param name="Ratio">Contrast ratio, between 1 and 21.</param>
public sealed record ContrastCheck(string Label, Rgba Foreground, Rgba Background, ContrastKind Kind, double Ratio)
{
    /// <summary>True if the pair meets the minimum WCAG level (AA for text, 3:1 for UI components).</summary>
    public bool Passes => Kind == ContrastKind.Ui ? Ratio >= 3 : Ratio >= 4.5;

    /// <summary>Localized WCAG grade reached by the pair (AAA, AA, AA large text, fail…).</summary>
    public string Grade => Kind switch
    {
        ContrastKind.Ui => Ratio >= 3 ? Strings.GradeUiPass : Strings.GradeFail,
        _ => Ratio >= 7 ? "AAA" : Ratio >= 4.5 ? "AA" : Ratio >= 3 ? Strings.GradeAaLargeText : Strings.GradeFail,
    };
}
