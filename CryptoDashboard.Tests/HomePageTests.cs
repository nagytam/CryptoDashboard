using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Tests;

[TestClass]
public class HomePageTests
{
    private static ServerFixture _server = null!;
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    [ClassInitialize]
    public static void StartServer(TestContext _)
    {
        _server = new ServerFixture();
    }

    [ClassCleanup]
    public static void StopServer()
    {
        _server.Dispose();
    }

    [TestInitialize]
    public async Task StartBrowser()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync();
    }

    [TestCleanup]
    public async Task StopBrowser()
    {
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }

        _playwright?.Dispose();
    }

    [TestMethod]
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

    // Every page resolves its services when it renders, so this catches a broken dependency wiring on each route.
    [TestMethod]
    [DataRow("simulator", "Trade simulator")]
    [DataRow("coin/BTCUSDT", "Bitcoin")]
    [DataRow("gemini-nano", "Gemini Nano status")]
    public async Task OtherPages_RenderTheirHeading(string route, string heading)
    {
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync(new Uri(_server.ServerAddress, route).ToString());

        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = heading }).First)
            .ToBeVisibleAsync(new() { Timeout = 60_000 });
    }
}
