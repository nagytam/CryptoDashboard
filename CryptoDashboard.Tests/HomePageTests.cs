using System.Text.RegularExpressions;
using CryptoDashboard.Services;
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
        await Assertions.Expect(page.GetByTestId(TestIds.HomeHeading))
            .ToBeVisibleAsync(new() { Timeout = 60_000 });
        await Assertions.Expect(page.GetByTestId(TestIds.CoinChartLink).First)
            .ToBeVisibleAsync();
    }

    [TestMethod]
    public async Task Simulator_ComparesStrategiesAndTogglesSignals()
    {
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync(new Uri(_server.ServerAddress, "simulator").ToString());

        var table = page.GetByTestId(TestIds.CompareTable);
        await Assertions.Expect(table).ToBeVisibleAsync(new() { Timeout = 60_000 });

        // Both parameterised strategies are plotted by default and their signals start hidden.
        var sma = page.GetByRole(AriaRole.Checkbox, new() { NameRegex = new Regex("^Plot SMA crossover") });
        var signals = page.GetByRole(AriaRole.Checkbox, new() { NameRegex = new Regex("^Show SMA crossover .* buy and sell signals") });
        await Assertions.Expect(sma).ToBeCheckedAsync();
        await Assertions.Expect(signals).Not.ToBeCheckedAsync();

        // Without a Syncfusion license key the trial dialog covers the page, so the inputs are clicked in the DOM.
        await signals.EvaluateAsync("input => input.click()");
        await Assertions.Expect(signals).ToBeCheckedAsync();

        await sma.EvaluateAsync("input => input.click()");
        await Assertions.Expect(sma).Not.ToBeCheckedAsync();
    }

    // Every page resolves its services when it renders, so this catches a broken dependency wiring on each route.
    [TestMethod]
    [DataRow("simulator", TestIds.SimulatorHeading)]
    [DataRow("coin/BTCUSDT", TestIds.CoinHeading)]
    [DataRow("gemini-nano", TestIds.GeminiNanoHeading)]
    public async Task OtherPages_RenderTheirHeading(string route, string headingTestId)
    {
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync(new Uri(_server.ServerAddress, route).ToString());

        await Assertions.Expect(page.GetByTestId(headingTestId))
            .ToBeVisibleAsync(new() { Timeout = 60_000 });
    }
}
