using System.ComponentModel.Composition;
using ColorSubjector.Core;
using ColorSubjector.Utils.Constants;
using DevToys.Api;

namespace ColorSubjector.SmartDetection;

/// <summary>
/// DevToys smart detection: when the clipboard contains a color (#hex, rgb(), hsl(), oklch()…),
/// DevToys automatically suggests the "Colors" tool.
/// Strict mode: names ("red") and hex values without "#" are ignored to avoid false positives.
/// </summary>
[Export(typeof(IDataTypeDetector))]
[DataTypeName(AppConstants.DataTypes.Color, baseName: PredefinedCommonDataTypeNames.Text)]
internal sealed class ColorDataTypeDetector : IDataTypeDetector
{
    private readonly ColorToolService _service = new();

    /// <summary>Checks whether the text found by the base "text" detector is a color.</summary>
    /// <param name="data">Raw clipboard data.</param>
    /// <param name="resultFromBaseDetector">Result of the text detector (the clipboard as a string).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A successful result carrying the trimmed text if it is a color.</returns>
    public ValueTask<DataDetectionResult> TryDetectDataAsync(
        object data,
        DataDetectionResult? resultFromBaseDetector,
        CancellationToken cancellationToken)
    {
        if (resultFromBaseDetector?.Data is string text
            && _service.IsUnambiguousColor(text, AppConstants.Limits.MaxDetectionLength))
        {
            return ValueTask.FromResult(new DataDetectionResult(Success: true, Data: text.Trim()));
        }

        return ValueTask.FromResult(DataDetectionResult.Unsuccessful);
    }
}
