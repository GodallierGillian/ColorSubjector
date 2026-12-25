using ColorSubjector.Models;
using ColorSubjector.Models.Palettes;

namespace ColorSubjector.UI.ColorTool;

/// <summary>
/// Values of the <c>--export</c> option: the names of <see cref="ExportFormat"/>, plus <see cref="None"/>.
/// The DevToys CLI cannot assign a nullable enum, so the absence of the option needs its own value.
/// </summary>
internal enum CliExportFormat
{
    /// <summary>No export: the conversions are printed.</summary>
    None,

    /// <inheritdoc cref="ExportFormat.CssVariables"/>
    CssVariables,

    /// <inheritdoc cref="ExportFormat.Scss"/>
    Scss,

    /// <inheritdoc cref="ExportFormat.TailwindV4"/>
    TailwindV4,

    /// <inheritdoc cref="ExportFormat.TailwindV3"/>
    TailwindV3,

    /// <inheritdoc cref="ExportFormat.Json"/>
    Json,
}
