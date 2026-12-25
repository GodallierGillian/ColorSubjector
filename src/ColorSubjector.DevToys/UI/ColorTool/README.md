# ColorTool

Interface and command line of the Color Tool tool.

## Files

| File | Role |
| --- | --- |
| `CliExportFormat.cs` | Values of the `--export` option: the names of `ExportFormat`, plus `None`. |
| `ColorPreviewHtmlRenderer.cs` | Builds the HTML displayed in the DevToys WebView. |
| `ColorToolCliCommand.cs` | Command line version of the tool. devtoys.cli color --input "#3b82f6" devtoys.cli color -i "oklch(62% 0.19 260)" --export TailwindV4 --output ./theme.css Without `--export`, the color is printed in every format; with it, the palette code is printed (or written to `--output`). |
| `ColorToolGuiTool.cs` | Graphical tool "Colors": color input, conversion table, palette export and an HTML preview (scales, variants, harmonies, website palette). |
