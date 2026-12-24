using Microsoft.Playwright;

namespace ColorSubjector.DocsGenerator.Scenarios;

/// <summary>
/// Screenshots of the Colors tool. A color must have been copied before DevToys started: smart detection fills it in.
/// </summary>
internal static class ColorToolScenario
{
    // Full screen layout.
    private const int Width = 1920;
    private const int Height = 1080;

    // High enough for every section of the preview to be laid out without scrolling.
    private const int PreviewHeight = 3200;

    public static async Task RunAsync(DevToysSession devToys, UiTexts texts, string color)
    {
        IPage page = devToys.Page;

        await devToys.SetViewportAsync(Width, Height);
        await devToys.WaitForSmartDetectionAsync();
        await devToys.OpenToolAsync(texts["LongDisplayTitle"]);

        await Assertions.Expect(InputOf(page, "cs-input").Locator("input[type=text]")).ToHaveValueAsync(color);
        await PreviewOf(page, color).WaitForAsync();
        await devToys.CaptureAsync("colors-overview.png", page.GetByRole(AriaRole.Main));

        await devToys.SelectAsync(page.Locator("#cs-export-format"), "Tailwind CSS v4 (@theme)");
        ILocator export = InputOf(page, "cs-export");
        await Assertions.Expect(export.Locator(".view-lines")).ToContainTextAsync("@theme");
        await devToys.CaptureAsync("colors-export.png", export);

        // The preview is an iframe: its sections are found by their titles.
        await devToys.SetViewportAsync(Width, PreviewHeight);
        ILocator preview = PreviewOf(page, color);
        await devToys.CaptureAsync("colors-picker.png", preview.Locator(".hero"));
        await devToys.CaptureAsync("colors-scale.png", Title("PreviewScaleTitle"), preview.Locator(".scale"), preview.Locator(".vrow").Last);
        await devToys.CaptureAsync("colors-harmonies.png", Title("PreviewHarmoniesTitle"), preview.Locator(".harmonies"));
        await devToys.CaptureAsync("colors-website.png", Title("PreviewWebTitle"), preview.Locator(".themes"));

        ILocator Title(string key) => preview.GetByRole(AriaRole.Heading, new() { Name = texts[key], Exact = true });
    }

    /// <summary>Finds a text input, whose identifier DevToys completes with a random suffix.</summary>
    private static ILocator InputOf(IPage page, string id)
        => page.Locator($".ui-text-input-wrapper[id^='{id}-']");

    /// <summary>Finds the preview once it is rendered for a color.</summary>
    private static ILocator PreviewOf(IPage page, string color)
        => page.FrameLocator("#cs-preview-iframe").Locator($"#cs-root[data-cur='{color}']");
}
