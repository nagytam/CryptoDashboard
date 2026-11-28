using Microsoft.Playwright;

namespace CryptoDashboard.Scenarios.Tests.Support;

// One Chromium browser and page per scenario, so each scenario starts from a clean state.
public sealed class BrowserSession : IAsyncDisposable
{
    private readonly IPlaywright _playwright;
    private readonly IBrowser _browser;
    private readonly List<string> _browserErrors = [];

    private BrowserSession(IPlaywright playwright, IBrowser browser, IPage page, Uri baseAddress)
    {
        _playwright = playwright;
        _browser = browser;
        Page = page;
        BaseAddress = baseAddress;

        // Errors the page logs or throws while the scenario runs. The hooks fail the scenario on them.
        page.Console += (_, message) =>
        {
            if (message.Type == "error")
            {
                _browserErrors.Add($"console error: {message.Text}");
            }
        };
        page.PageError += (_, error) => _browserErrors.Add($"uncaught exception: {error}");
        page.SetDefaultTimeout(Timeouts.Render);
    }

    public IPage Page { get; }

    // The address of the in-process server that hosts the published client.
    public Uri BaseAddress { get; }

    // The console errors and uncaught exceptions logged so far, in the order they happened.
    public IReadOnlyList<string> BrowserErrors => _browserErrors;

    public static async Task<BrowserSession> StartAsync(Uri baseAddress)
    {
        var playwright = await Playwright.CreateAsync();
        var browser = await playwright.Chromium.LaunchAsync();
        var page = await browser.NewPageAsync();
        return new BrowserSession(playwright, browser, page, baseAddress);
    }

    public async ValueTask DisposeAsync()
    {
        await _browser.DisposeAsync();
        _playwright.Dispose();
    }
}
