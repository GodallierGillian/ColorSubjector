using System.Globalization;
using System.Reflection;
using System.Resources;

namespace ColorSubjector.DocsGenerator;

/// <summary>
/// Reads the texts shown by the extension from its own resources, so that the selectors follow the renamed or
/// translated texts.
/// </summary>
/// <param name="culture">Language DevToys is displayed in.</param>
internal sealed class UiTexts(CultureInfo culture)
{
    private readonly ResourceManager _resources = new("ColorSubjector.Resources.Strings", Assembly.Load("ColorSubjector"));

    /// <summary>Gets a localized text.</summary>
    /// <param name="key">Key in <c>Strings.resx</c>.</param>
    public string this[string key] => _resources.GetString(key, culture)
        ?? throw new InvalidOperationException($"No text '{key}' in Strings.resx.");
}
