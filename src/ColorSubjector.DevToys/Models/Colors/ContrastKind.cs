namespace ColorSubjector.Models.Colors;

/// <summary>Kind of element whose contrast is checked, which determines the WCAG threshold.</summary>
public enum ContrastKind
{
    /// <summary>Body text: AA = 4.5:1, AAA = 7:1.</summary>
    Text,

    /// <summary>User interface component or large text: 3:1 is enough.</summary>
    Ui,
}
