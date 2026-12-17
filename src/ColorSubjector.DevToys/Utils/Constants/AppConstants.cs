namespace ColorSubjector.Utils.Constants;

/// <summary>
/// Cross-cutting constants of the extension: tool names, setting keys, data types, limits and exit codes.
/// </summary>
internal static class AppConstants
{
    /// <summary>Internal (non localized) name of the GUI tool, used by DevToys to identify it.</summary>
    public const string ToolName = "ColorSubjector";

    /// <summary>Internal name of the command line tool.</summary>
    public const string CliToolName = "ColorSubjector.Cli";

    /// <summary>Name of the CLI command: <c>devtoys.cli color --input "#3b82f6"</c>.</summary>
    public const string CliCommandName = "color";

    /// <summary>Short alias of the CLI command.</summary>
    public const string CliCommandAlias = "clr";

    /// <summary>Base name of the embedded <c>Resources/Strings.resx</c> file (root namespace + folder + file name).</summary>
    public const string ResourceBaseName = "ColorSubjector.Resources.Strings";

    /// <summary>Name of the built-in DevToys icon font.</summary>
    public const string FluentIconFont = "FluentSystemIcons";

    /// <summary>Glyph of the tool icon (ic_fluent_color_24_regular, a palette).</summary>
    public const char ToolIconGlyph = '';

    /// <summary>Glyph of the "random" button (ic_fluent_arrow_shuffle_24_regular).</summary>
    public const char ShuffleGlyph = '';

    /// <summary>Default color displayed the first time the tool is opened.</summary>
    public const string DefaultColor = "#3b82f6";

    /// <summary>
    /// Setting keys. Their values are kept identical to the first versions of the extension
    /// so that the settings already saved by users are preserved.
    /// </summary>
    public static class Settings
    {
        /// <summary>Last color typed by the user.</summary>
        public const string LastColor = "ColorSubjectorGui.LastColor";

        /// <summary>Last export format selected by the user.</summary>
        public const string ExportFormat = "ColorSubjectorGui.ExportFormat";
    }

    /// <summary>Smart detection data type names.</summary>
    public static class DataTypes
    {
        /// <summary>Data type produced by the clipboard detector when the text is a color.</summary>
        public const string Color = "ColorSubjector.Color";
    }

    /// <summary>Size limits applied to user inputs.</summary>
    public static class Limits
    {
        /// <summary>Maximum length of a text that the parser accepts.</summary>
        public const int MaxInputLength = 200;

        /// <summary>Maximum length of a clipboard text considered by the smart detection.</summary>
        public const int MaxDetectionLength = 80;

        /// <summary>Duration, in milliseconds, of the "copied" / "saved" notification.</summary>
        public const int NotificationDurationMs = 2500;
    }

    /// <summary>Exit codes returned by the command line tool.</summary>
    public static class ExitCodes
    {
        /// <summary>The command succeeded.</summary>
        public const int Success = 0;

        /// <summary>The color given by the user could not be parsed.</summary>
        public const int InvalidColor = 1;

        /// <summary>The output file could not be written.</summary>
        public const int FileError = 2;

        /// <summary>An unexpected error occurred.</summary>
        public const int UnexpectedError = 3;
    }
}
