using System.Globalization;

namespace ColorSubjector.Tests;

/// <summary>
/// Temporarily switches the current (UI) culture of the thread, so that localized texts can be asserted
/// regardless of the language of the machine running the tests.
/// </summary>
internal sealed class CultureScope : IDisposable
{
    private readonly CultureInfo _culture;
    private readonly CultureInfo _uiCulture;

    /// <summary>Switches the current culture and UI culture to <paramref name="name"/>.</summary>
    /// <param name="name">Culture name, e.g. "en-US" or "fr-FR".</param>
    public CultureScope(string name)
    {
        _culture = CultureInfo.CurrentCulture;
        _uiCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(name);
    }

    /// <summary>Restores the previous cultures.</summary>
    public void Dispose()
    {
        CultureInfo.CurrentCulture = _culture;
        CultureInfo.CurrentUICulture = _uiCulture;
    }
}
