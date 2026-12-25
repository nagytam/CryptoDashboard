using System.Text.RegularExpressions;
using TNagy.Webwright;

namespace CryptoDashboard.Scenarios.Tests.Support;

// One page per scenario, in its own browser context, so each scenario starts from a clean state. The browser itself
// is shared by the whole test run, see Hooks.
public sealed class BrowserSession : IAsyncDisposable
{
    private readonly BrowserContext _context;
    private readonly List<string> _browserErrors = [];

    private BrowserSession(BrowserContext context, Page page, Uri baseAddress)
    {
        _context = context;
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

    public Page Page { get; }

    // The address of the in-process server that hosts the published client.
    public Uri BaseAddress { get; }

    // The console errors and uncaught exceptions logged so far, in the order they happened.
    public IReadOnlyList<string> BrowserErrors => _browserErrors;

    public static async Task<BrowserSession> StartAsync(Browser browser, Uri baseAddress)
    {
        var context = await browser.NewContextAsync();

        // The page loads third-party scripts (analytics) and the scenarios must not depend on the internet. Requests to
        // other hosts get an empty success response, so a slow or refused third-party request cannot fail a scenario.
        await context.RouteAsync("**/*", async route =>
        {
            if (new Uri(route.Request.Url).Host == baseAddress.Host)
            {
                await route.ContinueAsync();
            }
            else
            {
                await route.FulfillAsync(new RouteFulfillOptions { Status = 200, Body = string.Empty });
            }
        });

        // The realtime price feeds open WebSockets to the exchanges. Those connections are not HTTP, so the route above
        // does not see them, and a refused exchange (for example HTTP 451 from a geo-blocked CI runner) would log a
        // console error. Other hosts get a socket that is accepted and stays silent: no messages, no errors.
        await context.RouteWebSocketAsync(OtherHostWebSocket(baseAddress), _ => { });

        var page = await context.NewPageAsync();

        return new BrowserSession(context, page, baseAddress);
    }

    // Matches a WebSocket URL whose host is not the app's host. The lookahead requires the host to be followed by a
    // port or a path, so "localhost" does not also exclude "localhost.example.com".
    private static Regex OtherHostWebSocket(Uri baseAddress) =>
        new($"^wss?://(?!{Regex.Escape(baseAddress.Host)}[:/])", RegexOptions.CultureInvariant);

    public async ValueTask DisposeAsync()
    {
        await _context.DisposeAsync();
    }
}
