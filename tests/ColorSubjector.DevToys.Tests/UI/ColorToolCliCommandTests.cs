using System.Reflection;
using ColorSubjector.Data;
using ColorSubjector.Models;
using ColorSubjector.Models.Palettes;
using ColorSubjector.UI.ColorTool;
using ColorSubjector.Utils.Constants;
using DevToys.Api;
using Microsoft.Extensions.Logging.Abstractions;

namespace ColorSubjector.Tests.UI;

/// <summary>Tests of the command line tool, writing to a temporary file instead of the console.</summary>
public sealed class ColorToolCliCommandTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ColorSubjectorCliTests", Guid.NewGuid().ToString("N"));

    /// <summary>Deletes the temporary folder.</summary>
    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    /// <summary>An invalid color returns the dedicated exit code.</summary>
    [Fact]
    public async Task InvalidColor_ReturnsInvalidColorExitCode()
    {
        var command = new ColorToolCliCommand(new LocalFileStorageService()) { Input = "notacolor" };

        int exitCode = await command.InvokeAsync(NullLogger.Instance, CancellationToken.None);

        Assert.Equal(AppConstants.ExitCodes.InvalidColor, exitCode);
    }

    /// <summary>With --export and --output, the palette code is written to the file.</summary>
    [Fact]
    public async Task ExportToFile_WritesPaletteCode()
    {
        string path = Path.Combine(_folder, "theme.css");
        var command = new ColorToolCliCommand(new LocalFileStorageService())
        {
            Input = "#3b82f6",
            Export = CliExportFormat.TailwindV4,
            Output = new FileInfo(path),
        };

        int exitCode = await command.InvokeAsync(NullLogger.Instance, CancellationToken.None);

        Assert.Equal(AppConstants.ExitCodes.Success, exitCode);
        string content = await File.ReadAllTextAsync(path);
        Assert.Contains("@theme {", content);
        Assert.Contains("--color-primary-", content);
    }

    /// <summary>The DevToys CLI fails to assign nullable value types (such as <c>ExportFormat?</c>).</summary>
    [Fact]
    public void Options_AreNotNullableValueTypes()
    {
        PropertyInfo[] options = typeof(ColorToolCliCommand)
            .GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(p => p.IsDefined(typeof(CommandLineOptionAttribute)))
            .ToArray();

        Assert.NotEmpty(options);
        Assert.All(options, p => Assert.Null(Nullable.GetUnderlyingType(p.PropertyType)));
    }

    /// <summary>Every export format is available from the command line.</summary>
    [Fact]
    public void CliExportFormats_MatchExportFormats()
        => Assert.Equal(
            Enum.GetNames<ExportFormat>().Prepend(nameof(CliExportFormat.None)),
            Enum.GetNames<CliExportFormat>());

    /// <summary>Without --export, the conversion table is written (one format per line).</summary>
    [Fact]
    public async Task ConversionsToFile_WritesEveryFormat()
    {
        string path = Path.Combine(_folder, "conversions.txt");
        var command = new ColorToolCliCommand(new LocalFileStorageService())
        {
            Input = "tomato",
            Output = new FileInfo(path),
        };

        int exitCode = await command.InvokeAsync(NullLogger.Instance, CancellationToken.None);

        Assert.Equal(AppConstants.ExitCodes.Success, exitCode);
        string[] lines = await File.ReadAllLinesAsync(path);
        Assert.Equal(17, lines.Length);
        Assert.Contains(lines, l => l.Contains("#ff6347"));
        Assert.Contains(lines, l => l.Contains("rgb(255 99 71)"));
    }

    /// <summary>A file that cannot be written returns the dedicated exit code.</summary>
    [Fact]
    public async Task UnwritableOutput_ReturnsFileErrorExitCode()
    {
        Directory.CreateDirectory(_folder);
        var command = new ColorToolCliCommand(new LocalFileStorageService())
        {
            Input = "#3b82f6",
            Output = new FileInfo(_folder), // a folder, not a file
        };

        int exitCode = await command.InvokeAsync(NullLogger.Instance, CancellationToken.None);

        Assert.Equal(AppConstants.ExitCodes.FileError, exitCode);
    }
}
