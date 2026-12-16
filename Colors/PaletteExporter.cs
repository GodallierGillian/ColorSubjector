using System.Text;

namespace ColorSubjector.Colors;

public enum ExportFormat
{
    CssVariables,
    Scss,
    TailwindV4,
    TailwindV3,
    Json,
}

/// <summary>Exporte la palette générée sous forme de code prêt à coller dans un projet web.</summary>
public static class PaletteExporter
{
    public static string Language(ExportFormat format) => format switch
    {
        ExportFormat.Scss => "scss",
        ExportFormat.TailwindV3 => "javascript",
        ExportFormat.Json => "json",
        _ => "css",
    };

    public static string Export(Palette p, ExportFormat format) => format switch
    {
        ExportFormat.Scss => Scss(p),
        ExportFormat.TailwindV4 => TailwindV4(p),
        ExportFormat.TailwindV3 => TailwindV3(p),
        ExportFormat.Json => Json(p),
        _ => Css(p),
    };

    private static IEnumerable<(string Name, IReadOnlyList<Swatch> Scale)> Scales(Palette p) =>
    [
        ("primary", p.Scale),
        ("secondary", p.SecondaryScale),
        ("accent", p.AccentScale),
        ("neutral", p.NeutralScale),
    ];

    private static string Css(Palette p)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"/* Palette générée depuis {p.Base.Hex} */");
        sb.AppendLine(":root {");
        foreach ((string name, IReadOnlyList<Swatch> scale) in Scales(p))
        {
            sb.AppendLine($"  /* {name} */");
            foreach (Swatch s in scale)
                sb.AppendLine($"  --{name}-{s.Label}: {s.Color.Hex};");
        }

        sb.AppendLine();
        sb.AppendLine("  /* Rôles - thème clair */");
        foreach ((string key, _, Rgba color) in p.Light.Roles)
            sb.AppendLine($"  --color-{key}: {color.Hex};");

        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("/* Thème sombre : automatique selon le système, ou forcé avec <html data-theme=\"dark\"> */");
        sb.AppendLine("@media (prefers-color-scheme: dark) {");
        sb.AppendLine("  :root:not([data-theme=\"light\"]) {");
        foreach ((string key, _, Rgba color) in p.Dark.Roles)
            sb.AppendLine($"    --color-{key}: {color.Hex};");

        sb.AppendLine("  }");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine(":root[data-theme=\"dark\"] {");
        foreach ((string key, _, Rgba color) in p.Dark.Roles)
            sb.AppendLine($"  --color-{key}: {color.Hex};");

        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string Scss(Palette p)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"// Palette générée depuis {p.Base.Hex}");
        foreach ((string name, IReadOnlyList<Swatch> scale) in Scales(p))
        {
            sb.AppendLine();
            sb.AppendLine($"// {name}");
            foreach (Swatch s in scale)
                sb.AppendLine($"${name}-{s.Label}: {s.Color.Hex};");
        }

        sb.AppendLine();
        sb.AppendLine("// Rôles - thème clair");
        foreach ((string key, _, Rgba color) in p.Light.Roles)
            sb.AppendLine($"$color-{key}: {color.Hex};");

        sb.AppendLine();
        sb.AppendLine("// Rôles - thème sombre");
        foreach ((string key, _, Rgba color) in p.Dark.Roles)
            sb.AppendLine($"$color-{key}-dark: {color.Hex};");

        sb.AppendLine();
        sb.AppendLine("// Map pratique pour @each");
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

    private static string TailwindV4(Palette p)
    {
        var sb = new StringBuilder();
        sb.AppendLine("@import \"tailwindcss\";");
        sb.AppendLine();
        sb.AppendLine($"/* Palette générée depuis {p.Base.Hex} : bg-primary-500, text-neutral-900, bg-surface… */");
        sb.AppendLine("@theme {");
        foreach ((string name, IReadOnlyList<Swatch> scale) in Scales(p))
        {
            foreach (Swatch s in scale)
                sb.AppendLine($"  --color-{name}-{s.Label}: {s.Color.Hex};");

            sb.AppendLine();
        }

        sb.AppendLine("  /* Rôles (thème clair) */");
        foreach ((string key, _, Rgba color) in p.Light.Roles)
            sb.AppendLine($"  --color-{key}: {color.Hex};");

        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("/* Thème sombre : surcharge des rôles */");
        sb.AppendLine("@media (prefers-color-scheme: dark) {");
        sb.AppendLine("  :root {");
        foreach ((string key, _, Rgba color) in p.Dark.Roles)
            sb.AppendLine($"    --color-{key}: {color.Hex};");

        sb.AppendLine("  }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string TailwindV3(Palette p)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"// tailwind.config.js - palette générée depuis {p.Base.Hex}");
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

        foreach ((string key, _, Rgba color) in p.Light.Roles)
            sb.AppendLine($"        '{key}': '{color.Hex}',");

        sb.AppendLine("      },");
        sb.AppendLine("    },");
        sb.AppendLine("  },");
        sb.AppendLine("};");
        return sb.ToString();
    }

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
}
