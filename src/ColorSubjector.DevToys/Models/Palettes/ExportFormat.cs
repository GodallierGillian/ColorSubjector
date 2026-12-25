namespace ColorSubjector.Models.Palettes;

/// <summary>Code formats in which a palette can be exported.</summary>
public enum ExportFormat
{
    /// <summary>CSS custom properties (<c>:root { --primary-500: … }</c>).</summary>
    CssVariables,

    /// <summary>SCSS variables and map.</summary>
    Scss,

    /// <summary>Tailwind CSS v4 <c>@theme</c> block.</summary>
    TailwindV4,

    /// <summary>Tailwind CSS v3 <c>tailwind.config.js</c>.</summary>
    TailwindV3,

    /// <summary>JSON design tokens.</summary>
    Json,
}
