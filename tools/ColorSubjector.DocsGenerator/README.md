# ColorSubjector.DocsGenerator

Takes the screenshots of the [wiki](https://github.com/GodallierGillian/ColorSubjector/wiki) by driving a real DevToys instance with Playwright.

Do not run it directly: `generate-docs.ps1`, at the root of the repository, builds it, starts DevToys and restores your settings and clipboard afterwards. It closes any running DevToys.

```powershell
.\generate-docs.ps1
.\generate-docs.ps1 -Language fr-FR -Theme Light -ImagesPath C:\Temp\captures
```

By default, the images are written to `../ColorSubjector.wiki/images`: clone the wiki next to this repository. Check them before publishing.

## Files

- `DevToysSession.cs`: connection to DevToys, navigation and captures.
- `Scenarios/`: one class per tool of the extension. Add yours, then call it from `Program.cs`.
- `UiTexts.cs`: localized texts used by the selectors.
