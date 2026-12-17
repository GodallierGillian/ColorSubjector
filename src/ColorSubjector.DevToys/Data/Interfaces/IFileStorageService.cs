namespace ColorSubjector.Data.Interfaces;

/// <summary>
/// Access to files: writing exported palettes to disk, either at a known path (CLI)
/// or at a location chosen by the user (GUI save dialog).
/// The contract allows the UI to be tested with a fake implementation.
/// </summary>
public interface IFileStorageService
{
    /// <summary>Indicates whether a file exists.</summary>
    /// <param name="path">Absolute or relative path of the file.</param>
    /// <returns>True if the file exists.</returns>
    bool FileExists(string path);

    /// <summary>Reads a whole UTF-8 text file.</summary>
    /// <param name="path">Absolute or relative path of the file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The content of the file.</returns>
    /// <exception cref="Utils.Exceptions.FileStorageException">The file cannot be read.</exception>
    Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>Writes (and replaces) a UTF-8 text file, creating the parent folders if needed.</summary>
    /// <param name="path">Absolute or relative path of the file.</param>
    /// <param name="content">Text to write.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="Utils.Exceptions.FileStorageException">The file cannot be written.</exception>
    Task WriteAllTextAsync(string path, string content, CancellationToken cancellationToken = default);

    /// <summary>Asks the user where to save a text, then writes it there.</summary>
    /// <param name="content">Text to write.</param>
    /// <param name="fileTypes">Allowed extensions, e.g. ".css".</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the file was saved, false if the user canceled the dialog.</returns>
    /// <exception cref="Utils.Exceptions.FileStorageException">The file cannot be written.</exception>
    /// <exception cref="InvalidOperationException">No save dialog is available (command line context).</exception>
    Task<bool> SaveWithPickerAsync(string content, IReadOnlyList<string> fileTypes, CancellationToken cancellationToken = default);
}
