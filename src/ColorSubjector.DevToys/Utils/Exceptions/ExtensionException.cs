namespace ColorSubjector.Utils.Exceptions;

/// <summary>
/// Base class of every business exception raised by the extension.
/// Catching it lets the UI and the CLI distinguish expected errors from unexpected ones.
/// </summary>
public class ExtensionException : Exception
{
    /// <summary>Creates an exception with a (localized) message.</summary>
    /// <param name="message">Message intended for the user.</param>
    public ExtensionException(string message)
        : base(message)
    {
    }

    /// <summary>Creates an exception with a (localized) message and the exception that caused it.</summary>
    /// <param name="message">Message intended for the user.</param>
    /// <param name="innerException">Original exception.</param>
    public ExtensionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Raised when a text cannot be interpreted as a color.</summary>
public sealed class ColorParseException : ExtensionException
{
    /// <summary>Creates the exception for the given input.</summary>
    /// <param name="input">Text that could not be parsed.</param>
    /// <param name="message">Message intended for the user.</param>
    public ColorParseException(string? input, string message)
        : base(message)
    {
        Input = input;
    }

    /// <summary>Text that could not be parsed.</summary>
    public string? Input { get; }
}

/// <summary>Raised when reading or writing a file fails (access denied, invalid path, disk full…).</summary>
public sealed class FileStorageException : ExtensionException
{
    /// <summary>Creates the exception for the given path.</summary>
    /// <param name="path">Path of the file involved, if known.</param>
    /// <param name="message">Message intended for the user.</param>
    /// <param name="innerException">Original I/O exception.</param>
    public FileStorageException(string? path, string message, Exception innerException)
        : base(message, innerException)
    {
        Path = path;
    }

    /// <summary>Path of the file involved, if known.</summary>
    public string? Path { get; }
}
