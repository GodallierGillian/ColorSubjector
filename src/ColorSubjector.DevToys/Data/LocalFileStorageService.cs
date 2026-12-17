using System.Globalization;
using System.Text;
using ColorSubjector.Data.Interfaces;
using ColorSubjector.Resources;
using ColorSubjector.Utils.Exceptions;
using DevToys.Api;

namespace ColorSubjector.Data;

/// <summary>
/// <see cref="IFileStorageService"/> implementation based on <see cref="System.IO"/> for paths,
/// and on the DevToys <see cref="IFileStorage"/> service for the save dialog.
/// </summary>
public sealed class LocalFileStorageService : IFileStorageService
{
    // UTF-8 without BOM: the usual encoding for CSS / JS / JSON files.
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    private readonly IFileStorage? _devToysStorage;

    /// <summary>Creates the service.</summary>
    /// <param name="devToysStorage">
    /// DevToys file storage service, required by <see cref="SaveWithPickerAsync"/> only (null in the CLI).
    /// </param>
    public LocalFileStorageService(IFileStorage? devToysStorage = null)
    {
        _devToysStorage = devToysStorage;
    }

    /// <inheritdoc />
    public bool FileExists(string path)
        => !string.IsNullOrWhiteSpace(path) && File.Exists(path);

    /// <inheritdoc />
    public async Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        try
        {
            return await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsIoError(ex))
        {
            throw new FileStorageException(path, Format(Strings.ErrorFileRead, path), ex);
        }
    }

    /// <inheritdoc />
    public async Task WriteAllTextAsync(string path, string content, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(content);

        try
        {
            string? folder = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);

            await File.WriteAllTextAsync(path, content, Utf8NoBom, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsIoError(ex))
        {
            throw new FileStorageException(path, Format(Strings.ErrorFileWrite, path), ex);
        }
    }

    /// <inheritdoc />
    public async Task<bool> SaveWithPickerAsync(
        string content,
        IReadOnlyList<string> fileTypes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(fileTypes);

        if (_devToysStorage is null)
            throw new InvalidOperationException("No save dialog is available in this context.");

        try
        {
            using Stream? stream = await _devToysStorage.PickSaveFileAsync(fileTypes.ToArray()).ConfigureAwait(false);
            if (stream is null)
                return false; // The user canceled the dialog.

            byte[] bytes = Utf8NoBom.GetBytes(content);
            await stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex) when (IsIoError(ex))
        {
            throw new FileStorageException(null, Strings.ErrorFileSave, ex);
        }
    }

    /// <summary>True for the exceptions that denote an expected file system error (and not a bug).</summary>
    private static bool IsIoError(Exception ex)
        => ex is IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException;

    /// <summary>Formats a localized message with the current culture.</summary>
    private static string Format(string format, string arg) => string.Format(CultureInfo.CurrentCulture, format, arg);
}
