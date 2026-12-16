using System.ComponentModel.Composition;
using ColorSubjector.Colors;
using DevToys.Api;

namespace ColorSubjector;

/// <summary>
/// Détection intelligente de DevToys : quand le presse-papiers contient une couleur (#hex, rgb(), hsl(), oklch()…),
/// DevToys propose automatiquement l'outil « Couleurs ».
/// Mode strict : les noms (« red ») et les hex sans « # » sont ignorés pour éviter les faux positifs.
/// </summary>
[Export(typeof(IDataTypeDetector))]
[DataTypeName(DataTypeName, baseName: PredefinedCommonDataTypeNames.Text)]
internal sealed class ColorDataTypeDetector : IDataTypeDetector
{
    public const string DataTypeName = "ColorSubjector.Color";

    public ValueTask<DataDetectionResult> TryDetectDataAsync(
        object data,
        DataDetectionResult? resultFromBaseDetector,
        CancellationToken cancellationToken)
    {
        if (resultFromBaseDetector?.Data is string text
            && text.Length <= 80
            && ColorParser.TryParse(text, strict: true, out _))
        {
            return ValueTask.FromResult(new DataDetectionResult(Success: true, Data: text.Trim()));
        }

        return ValueTask.FromResult(DataDetectionResult.Unsuccessful);
    }
}
