using ColorSubjector.Models.Colors;
using ColorSubjector.Resources;

namespace ColorSubjector.Models.Palettes;

/// <summary>A named color role of a website theme (e.g. <c>primary</c>, <c>text-muted</c>).</summary>
/// <param name="Key">Technical key, used as CSS variable / token name.</param>
/// <param name="Label">Localized label.</param>
/// <param name="Color">Color of the role.</param>
public sealed record ThemeRole(string Key, string Label, Rgba Color);

/// <summary>Color roles of a website theme (light or dark), with their contrast checks.</summary>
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
    /// <summary>WCAG checks of the main color pairs of the theme (filled by the palette generator).</summary>
    public IReadOnlyList<ContrastCheck> Checks { get; init; } = [];

    /// <summary>All the roles of the theme, in display / export order.</summary>
    public IReadOnlyList<ThemeRole> Roles =>
    [
        new("bg", Strings.RoleBackground, Background),
        new("surface", Strings.RoleSurface, Surface),
        new("border", Strings.RoleBorder, Border),
        new("text", Strings.RoleText, Text),
        new("text-muted", Strings.RoleTextMuted, TextMuted),
        new("primary", Strings.RolePrimary, Primary),
        new("primary-hover", Strings.RolePrimaryHover, PrimaryHover),
        new("on-primary", Strings.RoleOnPrimary, OnPrimary),
        new("secondary", Strings.RoleSecondary, Secondary),
        new("on-secondary", Strings.RoleOnSecondary, OnSecondary),
        new("accent", Strings.RoleAccent, Accent),
        new("on-accent", Strings.RoleOnAccent, OnAccent),
        new("link", Strings.RoleLink, Link),
        new("success", Strings.RoleSuccess, Success),
        new("warning", Strings.RoleWarning, Warning),
        new("danger", Strings.RoleDanger, Danger),
        new("info", Strings.RoleInfo, Info),
    ];
}
