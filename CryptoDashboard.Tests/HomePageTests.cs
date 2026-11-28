using Microsoft.Playwright;
using Xunit;

namespace CryptoDashboard.Tests;

public class HomePageTests : IClassFixture<ServerFixture>, IAsyncLifetime
{
    private readonly ServerFixture _server;
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public HomePageTests(ServerFixture server)
    {
        _server = server;
    }

    public async Task InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync();
    }

    public async Task DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }

        _playwright?.Dispose();
    }

    [Fact]
    public async Task HomePage_ShowsPriceTable()
    {
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync(_server.ServerAddress.ToString());

        // The client renders after WebAssembly starts, so allow time for it.
        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Crypto prices" }))
            .ToBeVisibleAsync(new() { Timeout = 60_000 });
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Chart" }).First)
            .ToBeVisibleAsync();
    }
}
