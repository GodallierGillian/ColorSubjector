using System.ComponentModel.Composition;
using ColorSubjector.Colors;
using ColorSubjector.Rendering;
using DevToys.Api;
using static DevToys.Api.GUI;

namespace ColorSubjector;

[Export(typeof(IGuiTool))]
[Name("ColorSubjector")]
[ToolDisplayInformation(
    IconFontName = "FluentSystemIcons",
    IconGlyph = '', // ic_fluent_color_24_regular (palette)
    GroupName = PredefinedCommonToolGroupNames.Converters,
    ResourceManagerAssemblyIdentifier = nameof(ColorSubjectorAssemblyIdentifier),
    ResourceManagerBaseName = Strings.BaseName,
    ShortDisplayTitleResourceName = Strings.ShortDisplayTitle,
    LongDisplayTitleResourceName = Strings.LongDisplayTitle,
    DescriptionResourceName = Strings.Description,
    AccessibleNameResourceName = Strings.AccessibleName,
    SearchKeywordsResourceName = Strings.SearchKeywords)]
[AcceptedDataTypeName(ColorDataTypeDetector.DataTypeName)]
internal sealed class ColorSubjectorGui : IGuiTool, IDisposable
{
    private const string FluentIcons = "FluentSystemIcons";
    private const char ShuffleGlyph = '';

    private static readonly SettingDefinition<string> LastColorSetting
        = new(name: $"{nameof(ColorSubjectorGui)}.LastColor", defaultValue: "#3b82f6");

    private static readonly SettingDefinition<ExportFormat> ExportFormatSetting
        = new(
            name: $"{nameof(ColorSubjectorGui)}.ExportFormat",
            defaultValue: ExportFormat.CssVariables,
            serialize: f => f.ToString(),
            deserialize: s => Enum.TryParse(s, out ExportFormat f) ? f : ExportFormat.CssVariables);

    private static readonly (string Label, ExportFormat Format)[] ExportFormats =
    [
        ("Variables CSS", ExportFormat.CssVariables),
        ("SCSS", ExportFormat.Scss),
        ("Tailwind CSS v4 (@theme)", ExportFormat.TailwindV4),
        ("Tailwind CSS v3 (config)", ExportFormat.TailwindV3),
        ("JSON (design tokens)", ExportFormat.Json),
    ];

    private enum GridRow { Input, Bars, Body }

    private enum GridColumn { Main }

    private readonly ISettingsProvider _settings;
    private readonly IClipboard _clipboard;
    private readonly IThemeListener _theme;

    private readonly IUISingleLineTextInput _input = SingleLineTextInput("cs-input");
    private readonly IUIInfoBar _errorBar = InfoBar("cs-error");
    private readonly IUIInfoBar _copiedBar = InfoBar("cs-copied");
    private readonly IUIDataGrid _conversions = DataGrid("cs-conversions");
    private readonly IUISelectDropDownList _exportFormatList = SelectDropDownList("cs-export-format");
    private readonly IUIMultiLineTextInput _export = MultiLineTextInput("cs-export");
    private readonly IUIWebView _preview = WebView("cs-preview");

    private string _currentText = string.Empty;
    private Rgba _currentColor;
    private Palette? _palette;
    private CancellationTokenSource? _copiedBarCts;

    [ImportingConstructor]
    public ColorSubjectorGui(ISettingsProvider settings, IClipboard clipboard, IThemeListener theme)
    {
        _settings = settings;
        _clipboard = clipboard;
        _theme = theme;
        _theme.ThemeChanged += OnThemeChanged;
    }

    public UIToolView View
    {
        get
        {
            if (_view is not null)
                return _view;

            ExportFormat format = _settings.GetSetting(ExportFormatSetting);
            int formatIndex = Math.Max(0, Array.FindIndex(ExportFormats, f => f.Format == format));

            _input
                .Title("Couleur  ·  HEX, RGB, HSL, HSV, HWB, CMYK, Lab, LCH, OKLab, OKLCH ou nom CSS")
                .CommandBarExtraContent(
                    Button("cs-random")
                        .Icon(FluentIcons, ShuffleGlyph)
                        .Text("Aléatoire")
                        .OnClick(OnRandomClick))
                .OnTextChanged(OnInputChanged);

            _errorBar
                .Warning()
                .NonClosable()
                .Title("Format de couleur non reconnu")
                .Description("Exemples : #3b82f6 · #38f · rgb(59 130 246) · rgba(59, 130, 246, 0.5) · hsl(217 91% 60%) · hsv(217, 76%, 96%) · cmyk(76%, 47%, 0%, 4%) · oklch(62% 0.19 260) · tomato · 0xFF3B82F6 · 59, 130, 246");

            _copiedBar
                .Success()
                .Closable();

            _conversions
                .Title("Conversions  ·  cliquez sur une ligne pour copier la valeur")
                .WithColumns("Format", "Valeur", "Remarque")
                .Extendable()
                .OnRowSelected(OnConversionSelectedAsync);

            _exportFormatList
                .WithItems(ExportFormats.Select(f => Item(f.Label, f.Format)).ToArray())
                .Select(formatIndex)
                .OnItemSelected(OnExportFormatSelected);

            _export
                .Title("Export de la palette")
                .ReadOnly()
                .Extendable()
                .Language(PaletteExporter.Language(format))
                .CommandBarExtraContent(_exportFormatList);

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
                        Cell(GridRow.Bars, GridColumn.Main, Stack().Vertical().SmallSpacing().WithChildren(_errorBar, _copiedBar)),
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

    private UIToolView? _view;

    public void OnDataReceived(string dataTypeName, object? parsedData)
    {
        if (dataTypeName == ColorDataTypeDetector.DataTypeName && parsedData is string text)
        {
            _input.Text(text.Trim());
            Update(text.Trim());
        }
    }

    public void Dispose()
    {
        _theme.ThemeChanged -= OnThemeChanged;
        _copiedBarCts?.Cancel();
        _copiedBarCts?.Dispose();
    }

    // ---------------------------------------------------------------- Événements

    private void OnInputChanged(string text) => Update(text);

    private void OnRandomClick()
    {
        // Couleur aléatoire « agréable » : luminosité et chroma moyennes en OKLCH.
        double l = 0.45 + Random.Shared.NextDouble() * 0.3;
        double c = 0.09 + Random.Shared.NextDouble() * 0.12;
        double h = Random.Shared.NextDouble() * 360;
        string hex = ColorMath.FromOklchInGamut(l, c, h).Quantize().Hex;
        _input.Text(hex);
        Update(hex);
    }

    private async ValueTask OnConversionSelectedAsync(IUIDataGridRow? row)
    {
        if (row?.Value is not string value || string.IsNullOrEmpty(value))
            return;

        await _clipboard.SetClipboardTextAsync(value);
        ShowCopied(value);
    }

    private void OnExportFormatSelected(IUIDropDownListItem? item)
    {
        if (item?.Value is not ExportFormat format)
            return;

        _settings.SetSetting(ExportFormatSetting, format);
        RefreshExport();
    }

    private void OnThemeChanged(object? sender, EventArgs e) => RefreshPreview();

    // ---------------------------------------------------------------- Mise à jour

    private void Update(string text)
    {
        _currentText = text ?? string.Empty;

        if (!ColorParser.TryParse(_currentText, out Rgba color))
        {
            if (string.IsNullOrWhiteSpace(_currentText))
            {
                _errorBar.Close();
            }
            else
            {
                _errorBar.Open();
            }

            // On garde l'affichage de la dernière couleur valide, mais le champ courant ne correspond plus :
            // on met à jour data-cur pour que le sélecteur de la WebView puisse toujours écrire dans le champ.
            RefreshPreview();
            return;
        }

        _errorBar.Close();
        _currentColor = color;
        _palette = PaletteGenerator.Generate(color);
        _settings.SetSetting(LastColorSetting, _currentText.Trim());

        _conversions.WithRows(
            ColorFormatter.All(color)
                .Select(f => Row(f.Value, Cell(f.Format), Cell(f.Value), Cell(f.Hint)))
                .ToArray());

        RefreshExport();
        RefreshPreview();
    }

    private void RefreshExport()
    {
        if (_palette is null)
            return;

        ExportFormat format = _settings.GetSetting(ExportFormatSetting);
        _export.Language(PaletteExporter.Language(format));
        _export.Text(PaletteExporter.Export(_palette, format));
    }

    private void RefreshPreview()
    {
        bool dark = _theme.ActualAppTheme == ApplicationTheme.Dark;
        _preview.RenderHTML(
            _palette is null
                ? HtmlRenderer.RenderEmpty(dark, "Saisissez une couleur pour afficher l'aperçu, les nuances et les harmonies.")
                : HtmlRenderer.Render(_currentColor, _palette, _currentText, dark));
    }

    private void ShowCopied(string value)
    {
        _copiedBarCts?.Cancel();
        _copiedBarCts?.Dispose();
        _copiedBarCts = new CancellationTokenSource();
        CancellationToken token = _copiedBarCts.Token;

        _copiedBar.Title("Copié dans le presse-papiers").Description(value).Open();

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(2.5), token);
                _copiedBar.Close();
            }
            catch (OperationCanceledException)
            {
            }
        });
    }
}
