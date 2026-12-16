using System.ComponentModel.Composition;
using DevToys.Api;

namespace ColorSubjector;

/// <summary>
/// Permet à DevToys de retrouver l'assembly qui contient les ressources (Strings.resx) de l'extension.
/// </summary>
[Export(typeof(IResourceAssemblyIdentifier))]
[Name(nameof(ColorSubjectorAssemblyIdentifier))]
internal sealed class ColorSubjectorAssemblyIdentifier : IResourceAssemblyIdentifier
{
    public ValueTask<FontDefinition[]> GetFontDefinitionsAsync()
        => ValueTask.FromResult(Array.Empty<FontDefinition>());
}

/// <summary>
/// Noms des ressources utilisées par <see cref="ToolDisplayInformationAttribute"/>.
/// </summary>
internal static class Strings
{
    public const string BaseName = "ColorSubjector.Strings";
    public const string ShortDisplayTitle = nameof(ShortDisplayTitle);
    public const string LongDisplayTitle = nameof(LongDisplayTitle);
    public const string Description = nameof(Description);
    public const string AccessibleName = nameof(AccessibleName);
    public const string SearchKeywords = nameof(SearchKeywords);
}
