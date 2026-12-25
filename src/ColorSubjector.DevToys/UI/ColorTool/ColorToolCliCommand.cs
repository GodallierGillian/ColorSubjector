using System.ComponentModel.Composition;
using System.Globalization;
using System.Text;
using ColorSubjector.Core;
using ColorSubjector.Data;
using ColorSubjector.Data.Interfaces;
using ColorSubjector.Models;
using ColorSubjector.Models.Colors;
using ColorSubjector.Models.Palettes;
using ColorSubjector.Resources;
using ColorSubjector.Utils.Constants;
using ColorSubjector.Utils.Exceptions;
using ColorSubjector.Utils.Logging;
using DevToys.Api;
using Microsoft.Extensions.Logging;

namespace ColorSubjector.UI.ColorTool;

/// <summary>
/// Command line version of the tool.
/// <example>
/// <code>
/// devtoys.cli color --input "#3b82f6"
/// devtoys.cli color -i "oklch(62% 0.19 260)" --export TailwindV4 --output ./theme.css
/// </code>
/// </example>
/// Without <c>--export</c>, the color is printed in every format; with it, the palette code is printed
/// (or written to <c>--output</c>).
/// </summary>
[Export(typeof(ICommandLineTool))]
[Name(AppConstants.CliToolName)]
[CommandName(
    Name = AppConstants.CliCommandName,
    Alias = AppConstants.CliCommandAlias,
    ResourceManagerBaseName = AppConstants.ResourceBaseName,
    DescriptionResourceName = nameof(Strings.CliDescription))]
internal sealed class ColorToolCliCommand : ICommandLineTool
{
    private readonly ColorToolService _service = new();
    private readonly IFileStorageService _fileStorage;

    /// <summary>Creates the command with the default file storage (System.IO).</summary>
    public ColorToolCliCommand()
        : this(new LocalFileStorageService())
    {
    }

    /// <summary>Creates the command with a given file storage (used by tests).</summary>
    /// <param name="fileStorage">File storage used to write <c>--output</c>.</param>
    internal ColorToolCliCommand(IFileStorageService fileStorage)
    {
        _fileStorage = fileStorage;
    }

    /// <summary>Color to analyze, in any supported notation.</summary>
    [CommandLineOption(
        Name = "input",
        Alias = "i",
        IsRequired = true,
        DescriptionResourceName = nameof(Strings.CliInputOptionDescription))]
    internal string? Input { get; set; }

    /// <summary>Unless <see cref="CliExportFormat.None"/>, prints the palette code in this format instead of the conversions.</summary>
    [CommandLineOption(
        Name = "export",
        Alias = "e",
        DescriptionResourceName = nameof(Strings.CliExportOptionDescription))]
    internal CliExportFormat Export { get; set; }

    /// <summary>If set, writes the result to this file instead of the console.</summary>
    [CommandLineOption(
        Name = "output",
        Alias = "o",
        DescriptionResourceName = nameof(Strings.CliOutputOptionDescription))]
    internal FileInfo? Output { get; set; }

    /// <summary>Runs the command.</summary>
    /// <param name="logger">DevToys logger (never receives the user input).</param>
    /// <param name="cancellationToken">Canceled when the user quits.</param>
    /// <returns>An exit code from <see cref="AppConstants.ExitCodes"/>.</returns>
    public async ValueTask<int> InvokeAsync(ILogger logger, CancellationToken cancellationToken)
    {
        try
        {
            ColorAnalysis analysis = _service.Analyze(Input);
            ExportFormat? export = Export == CliExportFormat.None ? null : Enum.Parse<ExportFormat>(Export.ToString());
            string result = export is ExportFormat format
                ? _service.Export(analysis.Palette, format)
                : FormatConversions(analysis);

            if (Output is null)
            {
                Console.WriteLine(result);
            }
            else
            {
                await _fileStorage.WriteAllTextAsync(Output.FullName, result, cancellationToken);
                Console.WriteLine(string.Format(CultureInfo.CurrentCulture, Strings.CliFileWritten, Output.FullName));
            }

            if (export is ExportFormat written)
                logger.LogExportWritten(written, result.Length);

            return AppConstants.ExitCodes.Success;
        }
        catch (ColorParseException ex)
        {
            logger.LogInvalidColorInput();
            Console.Error.WriteLine(ex.Message);
            Console.Error.WriteLine(Strings.InvalidColorDescription);
            return AppConstants.ExitCodes.InvalidColor;
        }
        catch (FileStorageException ex)
        {
            logger.LogFileOperationFailed("write", ex);
            Console.Error.WriteLine(ex.Message);
            return AppConstants.ExitCodes.FileError;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogUnexpectedError(nameof(InvokeAsync), ex);
            Console.Error.WriteLine(ex.Message);
            return AppConstants.ExitCodes.UnexpectedError;
        }
    }

    /// <summary>Formats the conversions as an aligned two-column table ("format  value  (remark)").</summary>
    /// <param name="analysis">Analysis to print.</param>
    /// <returns>The table, one format per line.</returns>
    internal static string FormatConversions(ColorAnalysis analysis)
    {
        int width = analysis.Conversions.Max(c => c.Format.Length) + 2;
        var sb = new StringBuilder();
        foreach (FormattedValue row in analysis.Conversions)
        {
            sb.Append(row.Format.PadRight(width)).Append(row.Value);
            if (!string.IsNullOrEmpty(row.Hint))
                sb.Append("  (").Append(row.Hint).Append(')');

            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }
}
