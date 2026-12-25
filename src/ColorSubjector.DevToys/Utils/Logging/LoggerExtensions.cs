using ColorSubjector.Models;
using ColorSubjector.Models.Palettes;
using Microsoft.Extensions.Logging;

namespace ColorSubjector.Utils.Logging;

/// <summary>
/// Strongly typed wrappers around <see cref="ILogger"/>.
/// <para>
/// As recommended by DevToys, the messages never contain what the user typed (it may be personal data):
/// only the kind of event and technical details are logged.
/// </para>
/// </summary>
internal static class LoggerExtensions
{
    private static readonly Action<ILogger, Exception?> InvalidColorInput =
        LoggerMessage.Define(
            LogLevel.Information,
            new EventId(1, nameof(LogInvalidColorInput)),
            "The input could not be parsed as a color.");

    private static readonly Action<ILogger, ExportFormat, int, Exception?> ExportWritten =
        LoggerMessage.Define<ExportFormat, int>(
            LogLevel.Information,
            new EventId(2, nameof(LogExportWritten)),
            "Palette exported as {Format} ({Length} characters).");

    private static readonly Action<ILogger, string, Exception?> FileOperationFailed =
        LoggerMessage.Define<string>(
            LogLevel.Warning,
            new EventId(3, nameof(LogFileOperationFailed)),
            "File operation '{Operation}' failed.");

    private static readonly Action<ILogger, string, Exception?> UnexpectedError =
        LoggerMessage.Define<string>(
            LogLevel.Error,
            new EventId(4, nameof(LogUnexpectedError)),
            "Unexpected error during '{Operation}'.");

    /// <summary>Logs that the user input is not a recognized color.</summary>
    /// <param name="logger">Target logger.</param>
    public static void LogInvalidColorInput(this ILogger logger)
        => InvalidColorInput(logger, null);

    /// <summary>Logs that a palette export has been produced (copied, saved or printed).</summary>
    /// <param name="logger">Target logger.</param>
    /// <param name="format">Export format.</param>
    /// <param name="length">Length of the generated code.</param>
    public static void LogExportWritten(this ILogger logger, ExportFormat format, int length)
        => ExportWritten(logger, format, length, null);

    /// <summary>Logs a failed file operation (the path is not logged).</summary>
    /// <param name="logger">Target logger.</param>
    /// <param name="operation">Name of the operation (read, write, save…).</param>
    /// <param name="exception">Exception raised by the operation.</param>
    public static void LogFileOperationFailed(this ILogger logger, string operation, Exception exception)
        => FileOperationFailed(logger, operation, exception);

    /// <summary>Logs an unexpected error.</summary>
    /// <param name="logger">Target logger.</param>
    /// <param name="operation">Name of the operation that failed.</param>
    /// <param name="exception">Exception raised.</param>
    public static void LogUnexpectedError(this ILogger logger, string operation, Exception exception)
        => UnexpectedError(logger, operation, exception);
}
