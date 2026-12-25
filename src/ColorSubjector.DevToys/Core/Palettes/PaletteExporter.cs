using System.Globalization;
using System.Text;
using ColorSubjector.Models;
using ColorSubjector.Models.Palettes;
using ColorSubjector.Resources;

namespace ColorSubjector.Core.Palettes;

/// <summary>Exports a generated palette as code ready to paste into a web project.</summary>
public static class PaletteExporter
{
    /// <summary>Gets the syntax highlighting language of a format (for the DevToys code editor).</summary>
    /// <param name="format">Export format.</param>
    /// <returns>A Monaco language identifier.</returns>
    public static string Language(ExportFormat format) => format switch
    {
        ExportFormat.Scss => "scss",
        ExportFormat.TailwindV3 => "javascript",
        ExportFormat.Json => "json",
        _ => "css",
    };

    /// <summary>Gets the usual file extension of a format (used by the save dialog).</summary>
    /// <param name="format">Export format.</param>
    /// <returns>An extension starting with a dot.</returns>
    public static string FileExtension(ExportFormat format) => format switch
    {
        ExportFormat.Scss => ".scss",
        ExportFormat.TailwindV3 => ".js",
        ExportFormat.Json => ".json",
        _ => ".css",
    };

    /// <summary>Gets the localized display name of a format.</summary>
    /// <param name="format">Export format.</param>
    /// <returns>The name shown in the format drop-down list.</returns>
    public static string DisplayName(ExportFormat format) => format switch
    {
        ExportFormat.Scss => "SCSS",
        ExportFormat.TailwindV4 => "Tailwind CSS v4 (@theme)",
        ExportFormat.TailwindV3 => "Tailwind CSS v3 (config)",
        ExportFormat.Json => Strings.ExportFormatJson,
        _ => Strings.ExportFormatCss,
    };

    /// <summary>Writes the palette in the requested format.</summary>
    /// <param name="p">Palette to export.</param>
    /// <param name="format">Export format.</param>
    /// <returns>The generated code.</returns>
    public static string Export(Palette p, ExportFormat format) => format switch
    {
        ExportFormat.Scss => Scss(p),
        ExportFormat.TailwindV4 => TailwindV4(p),
        ExportFormat.TailwindV3 => TailwindV3(p),
        ExportFormat.Json => Json(p),
        _ => Css(p),
    };

    /// <summary>Scales exported in every format, with their technical names.</summary>
    private static IEnumerable<(string Name, IReadOnlyList<Swatch> Scale)> Scales(Palette p) =>
    [
        ("primary", p.Scale),
        ("secondary", p.SecondaryScale),
        ("accent", p.AccentScale),
        ("neutral", p.NeutralScale),
    ];

    /// <summary>Localized "Palette generated from #xxxxxx" header.</summary>
    private static string Header(Palette p) => F(Strings.ExportHeader, p.Base.Hex);

    /// <summary>Exports the palette as CSS custom properties, with light / dark themes.</summary>
    private static string Css(Palette p)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"/* {Header(p)} */");
        sb.AppendLine(":root {");
        foreach ((string name, IReadOnlyList<Swatch> scale) in Scales(p))
        {
            sb.AppendLine($"  /* {name} */");
            foreach (Swatch s in scale)
                sb.AppendLine($"  --{name}-{s.Label}: {s.Color.Hex};");
        }

        sb.AppendLine();
        sb.AppendLine($"  /* {Strings.ExportLightRoles} */");
        foreach (ThemeRole role in p.Light.Roles)
            sb.AppendLine($"  --color-{role.Key}: {role.Color.Hex};");

        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine($"/* {Strings.ExportDarkThemeHint} */");
        sb.AppendLine("@media (prefers-color-scheme: dark) {");
        sb.AppendLine("  :root:not([data-theme=\"light\"]) {");
        foreach (ThemeRole role in p.Dark.Roles)
            sb.AppendLine($"    --color-{role.Key}: {role.Color.Hex};");

        sb.AppendLine("  }");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine(":root[data-theme=\"dark\"] {");
        foreach (ThemeRole role in p.Dark.Roles)
            sb.AppendLine($"  --color-{role.Key}: {role.Color.Hex};");

        sb.AppendLine("}");
        return sb.ToString();
    }

    /// <summary>Exports the palette as SCSS variables and a map.</summary>
    private static string Scss(Palette p)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"// {Header(p)}");
        foreach ((string name, IReadOnlyList<Swatch> scale) in Scales(p))
        {
            sb.AppendLine();
            sb.AppendLine($"// {name}");
            foreach (Swatch s in scale)
                sb.AppendLine($"${name}-{s.Label}: {s.Color.Hex};");
        }

        sb.AppendLine();
        sb.AppendLine($"// {Strings.ExportLightRoles}");
        foreach (ThemeRole role in p.Light.Roles)
            sb.AppendLine($"$color-{role.Key}: {role.Color.Hex};");

        sb.AppendLine();
        sb.AppendLine($"// {Strings.ExportDarkRoles}");
        foreach (ThemeRole role in p.Dark.Roles)
            sb.AppendLine($"$color-{role.Key}-dark: {role.Color.Hex};");

        sb.AppendLine();
        sb.AppendLine($"// {Strings.ExportScssMap}");
        sb.AppendLine("$palette: (");
        foreach ((string name, IReadOnlyList<Swatch> scale) in Scales(p))
        {
            sb.AppendLine($"  \"{name}\": (");
            foreach (Swatch s in scale)
                sb.AppendLine($"    {s.Label}: {s.Color.Hex},");

            sb.AppendLine("  ),");
        }

        sb.AppendLine(");");
        return sb.ToString();
    }

    /// <summary>Exports the palette as a Tailwind CSS v4 <c>@theme</c> block.</summary>
    private static string TailwindV4(Palette p)
    {
        var sb = new StringBuilder();
        sb.AppendLine("@import \"tailwindcss\";");
        sb.AppendLine();
        sb.AppendLine($"/* {Header(p)} : bg-primary-500, text-neutral-900, bg-surface… */");
        sb.AppendLine("@theme {");
        foreach ((string name, IReadOnlyList<Swatch> scale) in Scales(p))
        {
            foreach (Swatch s in scale)
                sb.AppendLine($"  --color-{name}-{s.Label}: {s.Color.Hex};");

            sb.AppendLine();
        }

        sb.AppendLine($"  /* {Strings.ExportLightRoles} */");
        foreach (ThemeRole role in p.Light.Roles)
            sb.AppendLine($"  --color-{role.Key}: {role.Color.Hex};");

        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine($"/* {Strings.ExportDarkOverride} */");
        sb.AppendLine("@media (prefers-color-scheme: dark) {");
        sb.AppendLine("  :root {");
        foreach (ThemeRole role in p.Dark.Roles)
            sb.AppendLine($"    --color-{role.Key}: {role.Color.Hex};");

        sb.AppendLine("  }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    /// <summary>Exports the palette as a Tailwind CSS v3 <c>tailwind.config.js</c>.</summary>
    private static string TailwindV3(Palette p)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"// tailwind.config.js - {Header(p)}");
        sb.AppendLine("/** @type {import('tailwindcss').Config} */");
        sb.AppendLine("module.exports = {");
        sb.AppendLine("  theme: {");
        sb.AppendLine("    extend: {");
        sb.AppendLine("      colors: {");
        foreach ((string name, IReadOnlyList<Swatch> scale) in Scales(p))
        {
            sb.AppendLine($"        {name}: {{");
            foreach (Swatch s in scale)
                sb.AppendLine($"          {s.Label}: '{s.Color.Hex}',");

            Swatch byDefault = scale.FirstOrDefault(s => s.IsBase) ?? scale[5];
            sb.AppendLine($"          DEFAULT: '{byDefault.Color.Hex}',");
            sb.AppendLine("        },");
        }

        foreach (ThemeRole role in p.Light.Roles)
            sb.AppendLine($"        '{role.Key}': '{role.Color.Hex}',");

        sb.AppendLine("      },");
        sb.AppendLine("    },");
        sb.AppendLine("  },");
        sb.AppendLine("};");
        return sb.ToString();
    }

    /// <summary>Exports the palette as JSON design tokens.</summary>
    private static string Json(Palette p)
    {
        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine($"  \"base\": \"{p.Base.Hex}\",");
        foreach ((string name, IReadOnlyList<Swatch> scale) in Scales(p))
        {
            sb.AppendLine($"  \"{name}\": {{");
            sb.AppendLine(string.Join(",\n", scale.Select(s => $"    \"{s.Label}\": \"{s.Color.Hex}\"")));
            sb.AppendLine("  },");
        }

        AppendTheme(sb, "light", p.Light, trailingComma: true);
        AppendTheme(sb, "dark", p.Dark, trailingComma: false);
        sb.AppendLine("}");
        return sb.ToString();

        static void AppendTheme(StringBuilder sb, string name, WebTheme theme, bool trailingComma)
        {
            sb.AppendLine($"  \"{name}\": {{");
            sb.AppendLine(string.Join(",\n", theme.Roles.Select(r => $"    \"{r.Key}\": \"{r.Color.Hex}\"")));
            sb.AppendLine(trailingComma ? "  }," : "  }");
        }
    }

    /// <summary>Formats a localized string with the current culture.</summary>
    private static string F(string format, params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);
}
