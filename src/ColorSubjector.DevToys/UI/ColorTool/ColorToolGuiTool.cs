using System.ComponentModel.Composition;
using ColorSubjector.Core;
using ColorSubjector.Core.Palettes;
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
using static DevToys.Api.GUI;

namespace ColorSubjector.UI.ColorTool;

/// <summary>
/// Graphical tool "Colors": color input, conversion table, palette export and an HTML preview
/// (scales, variants, harmonies, website palette).
/// </summary>
[Export(typeof(IGuiTool))]
[Name(AppConstants.ToolName)]
[ToolDisplayInformation(
    IconFontName = AppConstants.FluentIconFont,
    IconGlyph = AppConstants.ToolIconGlyph,
    GroupName = PredefinedCommonToolGroupNames.Converters,
    ResourceManagerAssemblyIdentifier = nameof(ColorSubjectorResourceAssemblyIdentifier),
    ResourceManagerBaseName = AppConstants.ResourceBaseName,
    ShortDisplayTitleResourceName = nameof(Strings.ShortDisplayTitle),
    LongDisplayTitleResourceName = nameof(Strings.LongDisplayTitle),
    DescriptionResourceName = nameof(Strings.Description),
    AccessibleNameResourceName = nameof(Strings.AccessibleName),
    SearchKeywordsResourceName = nameof(Strings.SearchKeywords))]
[AcceptedDataTypeName(AppConstants.DataTypes.Color)]
internal sealed class ColorToolGuiTool : IGuiTool, IDisposable
{
    private static readonly SettingDefinition<string> LastColorSetting
        = new(name: AppConstants.Settings.LastColor, defaultValue: AppConstants.DefaultColor);

    private static readonly SettingDefinition<ExportFormat> ExportFormatSetting
        = new(
            name: AppConstants.Settings.ExportFormat,
            defaultValue: ExportFormat.CssVariables,
            serialize: f => f.ToString(),
            deserialize: s => Enum.TryParse(s, out ExportFormat f) ? f : ExportFormat.CssVariables);

    private enum GridRow { Input, Bars, Body }

    private enum GridColumn { Main }

    private readonly ILogger _logger;
    private readonly ISettingsProvider _settings;
    private readonly IClipboard _clipboard;
    private readonly IThemeListener _theme;
    private readonly IFileStorageService _fileStorage;
    private readonly ColorToolService _service = new();

    private readonly IUISingleLineTextInput _input = SingleLineTextInput("cs-input");
    private readonly IUIInfoBar _errorBar = InfoBar("cs-error");
    private readonly IUIInfoBar _notificationBar = InfoBar("cs-notification");
    private readonly IUIDataGrid _conversions = DataGrid("cs-conversions");
    private readonly IUISelectDropDownList _exportFormatList = SelectDropDownList("cs-export-format");
    private readonly IUIMultiLineTextInput _export = MultiLineTextInput("cs-export");
    private readonly IUIWebView _preview = WebView("cs-preview");

    private UIToolView? _view;
    private string _currentText = string.Empty;
    private ColorAnalysis? _analysis;
    private CancellationTokenSource? _notificationCts;

    /// <summary>Creates the tool; the DevToys services are injected by MEF.</summary>
    /// <param name="settings">Settings storage (last color, export format).</param>
    /// <param name="clipboard">Clipboard, used to copy the conversions.</param>
    /// <param name="theme">Theme listener, to render the preview in light or dark mode.</param>
    /// <param name="fileStorage">DevToys file storage, used by the "Save" button.</param>
    [ImportingConstructor]
    public ColorToolGuiTool(
        ISettingsProvider settings,
        IClipboard clipboard,
        IThemeListener theme,
        IFileStorage fileStorage)
    {
        _logger = this.Log();
        _settings = settings;
        _clipboard = clipboard;
        _theme = theme;
        _fileStorage = new LocalFileStorageService(fileStorage);
        _theme.ThemeChanged += OnThemeChanged;
    }

    /// <summary>Builds (once) and returns the view of the tool.</summary>
    public UIToolView View
    {
        get
        {
            if (_view is not null)
                return _view;

            ExportFormat format = _settings.GetSetting(ExportFormatSetting);
            ExportFormat[] formats = Enum.GetValues<ExportFormat>();
            int formatIndex = Math.Max(0, Array.IndexOf(formats, format));

            _input
                .Title(Strings.InputTitle)
                .CommandBarExtraContent(
                    Button("cs-random")
                        .Icon(AppConstants.FluentIconFont, AppConstants.ShuffleGlyph)
                        .Text(Strings.RandomButton)
                        .OnClick(OnRandomClick))
                .OnTextChanged(OnInputChanged);

            _errorBar
                .Warning()
                .NonClosable()
                .Title(Strings.InvalidColorTitle)
                .Description(Strings.InvalidColorDescription);

            _notificationBar
                .Success()
                .Closable();

            _conversions
                .Title(Strings.ConversionsTitle)
                .WithColumns(Strings.ColumnFormat, Strings.ColumnValue, Strings.ColumnRemark)
                .Extendable()
                .OnRowSelected(OnConversionSelectedAsync);

            _exportFormatList
                .WithItems(formats.Select(f => Item(PaletteExporter.DisplayName(f), f)).ToArray())
                .Select(formatIndex)
                .OnItemSelected(OnExportFormatSelected);

            _export
                .Title(Strings.ExportTitle)
                .ReadOnly()
                .Extendable()
                .Language(PaletteExporter.Language(format))
                .CommandBarExtraContent(
                    Stack()
                        .Horizontal()
                        .SmallSpacing()
                        .WithChildren(
                            _exportFormatList,
                            Button("cs-save")
                                .Text(Strings.SaveButton)
                                .OnClick(OnSaveClickAsync)));

            _view = new UIToolView(
                isScrollable: false,
                Grid()
                    .RowMediumSpacing()
                    .Rows(
                        (GridRow.Input, UIGridLength.Auto),
                        (GridRow.Bars, UIGridLength.Auto),
                        (GridRow.Body, new UIGridLength(1, UIGridUnitType.Fraction)))
                    .Columns(
                        (GridColumn.Main, new UIGridLength(1, UIGridUnitType.Fraction)))
                    .Cells(
                        Cell(GridRow.Input, GridColumn.Main, _input),
                        Cell(GridRow.Bars, GridColumn.Main, Stack().Vertical().SmallSpacing().WithChildren(_errorBar, _notificationBar)),
                        Cell(
                            GridRow.Body,
                            GridColumn.Main,
                            SplitGrid()
                                .Vertical()
                                .LeftPaneLength(new UIGridLength(2, UIGridUnitType.Fraction))
                                .RightPaneLength(new UIGridLength(3, UIGridUnitType.Fraction))
                                .WithLeftPaneChild(
                                    SplitGrid()
                                        .Horizontal()
                                        .TopPaneLength(new UIGridLength(1, UIGridUnitType.Fraction))
                                        .BottomPaneLength(new UIGridLength(1, UIGridUnitType.Fraction))
                                        .WithTopPaneChild(_conversions)
                                        .WithBottomPaneChild(_export))
                                .WithRightPaneChild(_preview))));

            string initial = _settings.GetSetting(LastColorSetting);
            _input.Text(initial);
            Update(initial);

            return _view;
        }
    }

    /// <summary>Called by DevToys when the smart detection found a color in the clipboard.</summary>
    /// <param name="dataTypeName">Detected data type.</param>
    /// <param name="parsedData">Detected text.</param>
    public void OnDataReceived(string dataTypeName, object? parsedData)
    {
        if (dataTypeName == AppConstants.DataTypes.Color && parsedData is string text)
        {
            _input.Text(text.Trim());
            Update(text.Trim());
        }
    }

    /// <summary>Unsubscribes from the theme events and cancels the pending notification.</summary>
    public void Dispose()
    {
        _theme.ThemeChanged -= OnThemeChanged;
        _notificationCts?.Cancel();
        _notificationCts?.Dispose();
    }

    // ---------------------------------------------------------------- Events

    /// <summary>Recomputes everything when the input changes.</summary>
    private void OnInputChanged(string text) => Update(text);

    /// <summary>Replaces the input with a random pleasant color.</summary>
    private void OnRandomClick()
    {
        string hex = _service.CreateRandomColor();
        _input.Text(hex);
        Update(hex);
    }

    /// <summary>Copies the value of the clicked conversion row.</summary>
    private async ValueTask OnConversionSelectedAsync(IUIDataGridRow? row)
    {
        if (row?.Value is not string value || string.IsNullOrEmpty(value))
            return;

        await _clipboard.SetClipboardTextAsync(value);
        ShowNotification(Strings.CopiedTitle, value, isError: false);
    }

    /// <summary>Remembers the selected export format and refreshes the export.</summary>
    private void OnExportFormatSelected(IUIDropDownListItem? item)
    {
        if (item?.Value is not ExportFormat format)
            return;

        _settings.SetSetting(ExportFormatSetting, format);
        RefreshExport();
    }

    /// <summary>Saves the current export to a file chosen by the user.</summary>
    private async ValueTask OnSaveClickAsync()
    {
        if (_analysis is null)
            return;

        ExportFormat format = _settings.GetSetting(ExportFormatSetting);
        string code = _service.Export(_analysis.Palette, format);

        try
        {
            bool saved = await _fileStorage.SaveWithPickerAsync(code, [PaletteExporter.FileExtension(format)]);
            if (saved)
            {
                _logger.LogExportWritten(format, code.Length);
                ShowNotification(Strings.SavedTitle, PaletteExporter.DisplayName(format), isError: false);
            }
        }
        catch (FileStorageException ex)
        {
            _logger.LogFileOperationFailed("save", ex);
            ShowNotification(Strings.SaveErrorTitle, ex.Message, isError: true);
        }
    }

    /// <summary>Re-renders the preview with the colors of the new theme.</summary>
    private void OnThemeChanged(object? sender, EventArgs e) => RefreshPreview();

    // ---------------------------------------------------------------- Refresh

    /// <summary>Parses the input and refreshes the conversions, the export and the preview.</summary>
    private void Update(string text)
    {
        _currentText = text ?? string.Empty;

        if (!_service.TryAnalyze(_currentText, out ColorAnalysis? analysis) || analysis is null)
        {
            if (string.IsNullOrWhiteSpace(_currentText))
            {
                _errorBar.Close();
            }
            else
            {
                _errorBar.Open();
            }

            // The last valid color stays displayed, but the preview must know the new input text
            // so that the color picker of the WebView can still find (and write into) the input field.
            RefreshPreview();
            return;
        }

        _errorBar.Close();
        _analysis = analysis;
        _settings.SetSetting(LastColorSetting, analysis.Input);

        _conversions.WithRows(
            analysis.Conversions
                .Select(f => Row(f.Value, Cell(f.Format), Cell(f.Value), Cell(f.Hint)))
                .ToArray());

        RefreshExport();
        RefreshPreview();
    }

    /// <summary>Regenerates the export code in the selected format.</summary>
    private void RefreshExport()
    {
        if (_analysis is null)
            return;

        ExportFormat format = _settings.GetSetting(ExportFormatSetting);
        _export.Language(PaletteExporter.Language(format));
        _export.Text(_service.Export(_analysis.Palette, format));
    }

    /// <summary>Renders the HTML preview (or an empty state if no color was typed yet).</summary>
    private void RefreshPreview()
    {
        bool dark = _theme.ActualAppTheme == ApplicationTheme.Dark;
        _preview.RenderHTML(
            _analysis is null
                ? ColorPreviewHtmlRenderer.RenderEmpty(dark, Strings.PreviewEmpty)
                : ColorPreviewHtmlRenderer.Render(_analysis.Color, _analysis.Palette, _currentText, dark));
    }

    /// <summary>Shows a notification that closes itself after a few seconds.</summary>
    /// <param name="title">Title of the notification.</param>
    /// <param name="description">Detail (copied value, error message…).</param>
    /// <param name="isError">True to display it as an error.</param>
    private void ShowNotification(string title, string description, bool isError)
    {
        _notificationCts?.Cancel();
        _notificationCts?.Dispose();
        _notificationCts = new CancellationTokenSource();
        CancellationToken token = _notificationCts.Token;

        if (isError)
            _notificationBar.Error();
        else
            _notificationBar.Success();

        _notificationBar.Title(title).Description(description).Open();

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(AppConstants.Limits.NotificationDurationMs, token);
                _notificationBar.Close();
            }
            catch (OperationCanceledException)
            {
                // A newer notification replaced this one.
            }
        });
    }
}
