using System.ComponentModel.Composition;
using System.Reflection;
using DevToys.Api;

namespace ColorSubjector;

/// <summary>
/// MEF entry point that lets DevToys find the assembly containing the extension resources
/// (Resources/Strings.resx and its translations) and the embedded icon fonts.
/// </summary>
[Export(typeof(IResourceAssemblyIdentifier))]
[Name(nameof(ColorSubjectorResourceAssemblyIdentifier))]
internal sealed class ColorSubjectorResourceAssemblyIdentifier : IResourceAssemblyIdentifier
{
    /// <summary>
    /// Returns the icon fonts embedded in the assembly (the <c>Assets/Fonts/*.ttf</c> files).
    /// The font family name is the file name without its extension.
    /// </summary>
    /// <returns>The font definitions (empty when no font is embedded).</returns>
    public ValueTask<FontDefinition[]> GetFontDefinitionsAsync()
    {
        Assembly assembly = typeof(ColorSubjectorResourceAssemblyIdentifier).Assembly;
        FontDefinition[] fonts = assembly
            .GetManifestResourceNames()
            .Where(name => name.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase))
            .Select(name => new FontDefinition(FontFamilyFromResourceName(name), assembly.GetManifestResourceStream(name)!))
            .ToArray();

        return ValueTask.FromResult(fonts);
    }

    /// <summary>Extracts "MyIcons" from "ColorSubjector.Assets.Fonts.MyIcons.ttf".</summary>
    private static string FontFamilyFromResourceName(string resourceName)
    {
        string withoutExtension = resourceName[..^".ttf".Length];
        int lastDot = withoutExtension.LastIndexOf('.');
        return lastDot >= 0 ? withoutExtension[(lastDot + 1)..] : withoutExtension;
    }
}
