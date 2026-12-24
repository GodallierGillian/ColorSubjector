using Microsoft.Playwright;

namespace ColorSubjector.DocsGenerator;

/// <summary>
/// Drives the web view of a running DevToys instance: opens tools, operates their controls and takes screenshots.
/// The elements are found by the identifiers given in the extension code, which DevToys keeps in the page, or by
/// their visible text.
/// </summary>
internal sealed class DevToysSession : IAsyncDisposable
{
    private const int TimeoutMs = 15_000;
    private const double PixelsPerCssPixel = 1.5;

    private readonly IPlaywright _playwright;
    private readonly IBrowser _browser;
    private readonly ICDPSession _cdp;
    private readonly string _imagesFolder;

    private DevToysSession(IPlaywright playwright, IBrowser browser, IPage page, ICDPSession cdp, string imagesFolder)
    {
        _playwright = playwright;
        _browser = browser;
        Page = page;
        _cdp = cdp;
        _imagesFolder = imagesFolder;
    }

    /// <summary>Gets the DevToys page.</summary>
    public IPage Page { get; }

    /// <summary>
    /// Connects to DevToys and waits for its interface.
    /// </summary>
    /// <param name="endpoint">Address of the remote debugging port.</param>
    /// <param name="imagesFolder">Folder receiving the screenshots.</param>
    /// <param name="darkTheme">Whether DevToys runs with its dark theme.</param>
    public static async Task<DevToysSession> ConnectAsync(string endpoint, string imagesFolder, bool darkTheme)
    {
        Directory.CreateDirectory(imagesFolder);
        IPlaywright playwright = await Playwright.CreateAsync();
        try
        {
            IBrowser browser = await playwright.Chromium.ConnectOverCDPAsync(endpoint);
            IBrowserContext context = browser.Contexts[0];
            IPage page = context.Pages.Count > 0 ? context.Pages[0] : await context.WaitForPageAsync();
            page.SetDefaultTimeout(TimeoutMs);
            await page.Locator(".sidebar-item").First.WaitForAsync(new() { State = WaitForSelectorState.Attached });

            // The page is transparent (the window draws the Mica effect behind it): paint the background of the theme.
            string background = darkTheme ? "#202020" : "#f3f3f3";
            await page.AddStyleTagAsync(new() { Content = $"html, body {{ background: {background} !important; }}" });

            ICDPSession cdp = await context.NewCDPSessionAsync(page);
            return new DevToysSession(playwright, browser, page, cdp, imagesFolder);
        }
        catch
        {
            playwright.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Lays the page out at a given size, whatever the size of the window and the scale of the screen.
    /// </summary>
    public async Task SetViewportAsync(int width, int height)
    {
        await _cdp.SendAsync("Emulation.setDeviceMetricsOverride", new Dictionary<string, object>
        {
            ["width"] = width,
            ["height"] = height,
            ["deviceScaleFactor"] = 1,
            ["mobile"] = false,
        });
        await Page.WaitForFunctionAsync("size => innerWidth === size[0] && innerHeight === size[1]", new[] { width, height });
        await SettleAsync();
    }

    /// <summary>
    /// Waits until DevToys has recognized the content of the clipboard (light bulb in the sidebar).
    /// </summary>
    public Task WaitForSmartDetectionAsync()
        => Page.Locator(".sidebar-item img[src*='idea']").First.WaitForAsync(new() { State = WaitForSelectorState.Attached });

    /// <summary>
    /// Opens a tool from the search box.
    /// </summary>
    /// <param name="title">Full title of the tool, as listed in the search results.</param>
    public async Task OpenToolAsync(string title)
    {
        ILocator search = Page.Locator("input[type=search]").First;
        if (!await search.IsVisibleAsync())
        {
            // Sidebar collapsed: the first visible button controlling it expands it.
            await Page.Locator("button[aria-controls]:visible").First.ClickAsync();
        }

        await search.FillAsync(title);
        await Page.Locator(".auto-suggest-box-drop-down.popover-open").GetByRole(AriaRole.Listitem)
            .Filter(new() { Has = Page.GetByText(title, new() { Exact = true }) })
            .First.ClickAsync();
        await Page.GetByRole(AriaRole.Main).GetByText(title, new() { Exact = true }).First.WaitForAsync();
        await SettleAsync();
    }

    /// <summary>
    /// Picks an item of the drop-down list of an element.
    /// </summary>
    /// <param name="owner">The setting or the list.</param>
    /// <param name="item">Text of the item.</param>
    public async Task SelectAsync(ILocator owner, string item)
    {
        await owner.Locator(".combo-box-button").ClickAsync();
        await Page.Locator(".popover-open").GetByRole(AriaRole.Listitem)
            .Filter(new() { Has = Page.GetByText(item, new() { Exact = true }) })
            .ClickAsync();
        await Assertions.Expect(owner.Locator(".combo-box-button")).ToContainTextAsync(item);
    }

    /// <summary>
    /// Captures the area covered by the given elements.
    /// </summary>
    /// <param name="fileName">Name of the PNG file.</param>
    /// <param name="elements">Elements that must be visible in the image.</param>
    public async Task CaptureAsync(string fileName, params ILocator[] elements)
    {
        // No hover effect nor focused field; an open menu keeps the focus, needed to close it with Escape.
        await Page.Mouse.MoveAsync(0, 0);
        await Page.EvaluateAsync("() => document.querySelector('.popover-open') || document.activeElement?.blur()");
        await SettleAsync();

        float left = float.MaxValue, top = float.MaxValue, right = 0, bottom = 0;
        foreach (ILocator element in elements)
        {
            await element.WaitForAsync();
            LocatorBoundingBoxResult box = await element.BoundingBoxAsync()
                ?? throw new InvalidOperationException($"{fileName}: {element} is not displayed.");
            left = Math.Min(left, box.X);
            top = Math.Min(top, box.Y);
            right = Math.Max(right, box.X + box.Width);
            bottom = Math.Max(bottom, box.Y + box.Height);
        }

        int[] viewport = await Page.EvaluateAsync<int[]>("() => [innerWidth, innerHeight]");
        if (top < 0 || bottom > viewport[1])
            throw new InvalidOperationException($"{fileName}: the captured area ({top:0} to {bottom:0}) does not fit in the viewport ({viewport[1]}).");

        // DevToys lets wide menus overflow on the right.
        right = Math.Min(right, viewport[0]);

        string path = Path.Combine(_imagesFolder, fileName);
        // Page.ScreenshotAsync ignores the emulated scale factor in WebView2: ask for a sharper image directly.
        System.Text.Json.JsonElement? result = await _cdp.SendAsync("Page.captureScreenshot", new Dictionary<string, object>
        {
            ["format"] = "png",
            ["clip"] = new Dictionary<string, object>
            {
                ["x"] = left,
                ["y"] = top,
                ["width"] = right - left,
                ["height"] = bottom - top,
                ["scale"] = PixelsPerCssPixel,
            },
        });
        string data = result?.GetProperty("data").GetString()
            ?? throw new InvalidOperationException($"{fileName}: DevToys returned no image.");
        await File.WriteAllBytesAsync(path, Convert.FromBase64String(data));
        Console.WriteLine($"Captured {path}");
    }

    /// <summary>
    /// Waits until the fonts are loaded, the finite animations are over and the DOM has stopped changing.
    /// </summary>
    public Task SettleAsync()
        => Page.EvaluateAsync(
            """
            async () => {
                const deadline = performance.now() + 5000;
                await document.fonts.ready;
                await new Promise(resolve => {
                    let last = performance.now();
                    const observer = new MutationObserver(() => last = performance.now());
                    observer.observe(document.body, { subtree: true, childList: true, attributes: true, characterData: true });
                    const animating = () => document.getAnimations().some(a =>
                        a.playState === 'running' && a.effect?.getComputedTiming().endTime !== Infinity);
                    const check = () => {
                        const now = performance.now();
                        if ((now - last > 300 && !animating()) || now > deadline) {
                            observer.disconnect();
                            resolve();
                        } else {
                            setTimeout(check, 50);
                        }
                    };
                    check();
                });
            }
            """);

    /// <summary>
    /// Disconnects from DevToys, which keeps running.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        await _browser.CloseAsync();
        _playwright.Dispose();
    }
}
