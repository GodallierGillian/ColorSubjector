# ColorSubjector — DevToys extension

Color picker, converter and palette generator for [DevToys 2](https://devtoys.app).
Available in **English** and **French** (follows the DevToys language setting).

[Version française plus bas](#français)

## Features

- **Free input**: `#3b82f6`, `#38f`, `#3b82f680`, `rgb(59 130 246)`, `rgba(59, 130, 246, .5)`,
  `hsl(217 91% 60%)`, `hsv(217, 76%, 96%)`, `hwb(…)`, `cmyk(76%, 47%, 0%, 4%)`, `lab(…)`, `lch(…)`,
  `oklab(…)`, `oklch(62% 0.19 260)`, CSS names (`tomato`), `0xFF3B82F6`, `59, 130, 246`…
- **Graphical picker** ("Open the color picker…") and **Random** button.
- **Conversions** to 17 formats; click a row to copy the value.
- **WCAG contrast** of the color with a white / black text, and the recommended text color.
- **50 → 950 scale** (Tailwind-like, computed in OKLCH around your color).
- **Variants**: tints, shades and tones from 10% to 90%.
- **Harmonies**: complementary, split complementary, analogous, triadic, tetradic, square, monochrome.
- **Website palette**, light and dark: background, surface, border, text, primary, secondary, accent, link,
  states (success, warning, error, info), adjusted to meet contrasts, with a website mockup and a WCAG table.
- **Export**: CSS variables, SCSS, Tailwind v4 (`@theme`), Tailwind v3 (config), JSON — copy or **save to a file**.
- **Smart detection**: when the clipboard contains a color, DevToys suggests the tool.
- **Command line**:

  ```sh
  devtoys.cli color --input "#3b82f6"                                  # every format
  devtoys.cli color -i "oklch(62% 0.19 260)" -e TailwindV4 -o theme.css  # palette export to a file
  ```

  Exit codes: `0` success, `1` invalid color, `2` file error, `3` unexpected error.

## Installation

1. `dotnet pack src/ColorSubjector.DevToys -c Release -o artifacts`
   (or download the `.nupkg` produced by the GitHub Actions workflow).
2. In DevToys: **Settings → Manage extensions → Install an extension**, then pick the `.nupkg`.
3. Restart DevToys: the **Colors** tool appears in the *Converters* group.

## Project structure

Every folder has a `README.md` describing its role and files: start with [src/ColorSubjector.DevToys](src/ColorSubjector.DevToys/README.md).

```
src/ColorSubjector.DevToys/
├── Assets/Fonts/          Embedded icon fonts (*.ttf), loaded automatically
├── Core/                  Pure business logic (parsing, color math, palettes, export) — no DevToys dependency
├── Data/                  File access (IFileStorageService + System.IO / DevToys implementation)
├── Models/                DTOs, enums, records
├── Properties/            launchSettings.json (debugging with DevToys.exe)
├── Resources/             Strings.resx (English) and Strings.fr.resx (French)
├── SmartDetection/        Clipboard detector
├── UI/ColorTool/          GUI tool, CLI command and HTML preview renderer
└── Utils/                 Constants, exceptions, logging wrappers
tests/ColorSubjector.DevToys.Tests/   xUnit tests (Core, Data, UI/CLI)
```

## Development

- Target: `net8.0` (DevToys 2.x runs on .NET 8), `DevToys.Api` 2.0.10-preview.
- Build and test: `dotnet test ColorSubjector.DevToys.sln`.
- Debugging: set the `DevToysGuiDebugEntryPoint` environment variable to `DevToys.exe`, then run the VS Code
  profile "Lancer DevToys Debug" or the Visual Studio profile "DevToys GUI"; both pass `EXTRAPLUGIN` pointing to the build output.
- **Translations**: add a key to `Resources/Strings.resx` (English) **and** `Resources/Strings.fr.resx` (French).
  The strongly typed `Strings` class is generated at build time. To add a language, add `Strings.<culture>.resx`
  and the culture to `SatelliteResourceLanguages` in the `.csproj`.

## License

Apache License 2.0 — see [LICENSE.md](LICENSE.md) and [NOTICE](NOTICE).

---

## Français

Sélecteur, convertisseur et générateur de palettes de couleurs pour DevToys 2, disponible en **anglais** et en **français**
(la langue suit le réglage de DevToys).

- **Saisie libre** dans tous les formats courants (HEX, RGB, HSL, HSV, HWB, CMYK, Lab, LCH, OKLab, OKLCH, noms CSS…).
- **Conversions** vers 17 formats (un clic copie la valeur), **contraste WCAG** avec un texte blanc / noir.
- **Nuances 50 → 950**, **variantes** (teintes, ombres, tons), **harmonies**.
- **Palette pour site web** en thème clair et sombre, ajustée pour respecter les contrastes, avec maquette et tableau WCAG.
- **Export** CSS / SCSS / Tailwind v4 / Tailwind v3 / JSON, à copier ou **enregistrer dans un fichier**.
- **Détection intelligente** du presse-papiers et **ligne de commande** (`devtoys.cli color --input "#3b82f6"`).

Installation : `dotnet pack src/ColorSubjector.DevToys -c Release -o artifacts`, puis dans DevToys
**Paramètres → Gérer les extensions → Installer une extension** et redémarrer : l'outil **Couleurs** apparaît
dans le groupe *Convertisseurs*.
