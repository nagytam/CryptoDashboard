using CryptoDashboard.Components;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Simulation;
using CryptoDashboard.PageModels;
using CryptoDashboard.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests.PageModels;

[TestClass]
public class SimulatorPageModelTests
{
    private const string PageUrl = "https://example.test/simulator";

    private static readonly DateOnly LastDay = new(2026, 11, 30);

    // 400 days of history, so the default one-year period has a full year before it starts.
    private static readonly CoinHistory Btc = new("BTCUSDT", "Bitcoin", Candles.Daily(LastDay, 400));
    private static readonly CoinHistory Eth = new("ETHUSDT", "Ethereum", Candles.Daily(LastDay, 400));

    private sealed record Page(SimulatorPageModel Model, List<string> Replaced);

    private static Page Create(string url = PageUrl)
    {
        var browser = new FakeBrowser();
        var model = new SimulatorPageModel(new FakePriceHistory(Btc, Eth), new SettingsStore(browser), new BrowserFiles(browser))
        {
            CurrentUri = () => url,
        };
        var replaced = new List<string>();
        model.ReplaceUrl = replaced.Add;
        return new Page(model, replaced);
    }

    [TestMethod]
    public async Task LoadAsync_NoLink_SelectsTheFirstCoinAndRunsEveryStrategy()
    {
        var (model, _) = Create();

        await model.LoadAsync();

        Assert.AreEqual("BTCUSDT", model.Form.Symbol);
        Assert.IsNull(model.Error);
        Assert.IsNotNull(model.Result);
        Assert.AreEqual(3, model.Runs.Count, "two strategies and buy and hold");
        Assert.IsFalse(model.IsResultStale);
    }

    [TestMethod]
    public async Task LoadAsync_LinkCarriesTheCoinStrategyAndInvestment_AppliesThem()
    {
        var (model, _) = Create($"{PageUrl}?coin=ETHUSDT&strategy=rsi&investment=2500");

        await model.LoadAsync();

        Assert.AreEqual("ETHUSDT", model.Form.Symbol);
        Assert.AreEqual(StrategyKind.RsiMeanReversion, model.Form.Strategy);
        Assert.AreEqual(2500m, model.Form.Investment);
    }

    [TestMethod]
    public async Task Run_WritesTheSettingsIntoTheAddress()
    {
        var (model, replaced) = Create();
        await model.LoadAsync();

        model.Run();

        Assert.AreEqual(1, replaced.Count);
        Assert.IsTrue(replaced[0].StartsWith(PageUrl + "?", StringComparison.Ordinal));
        StringAssert.Contains(replaced[0], "coin=BTCUSDT");
        StringAssert.Contains(replaced[0], "strategy=sma");
    }

    [TestMethod]
    public async Task SetFromDate_TextThatIsNotADate_KeepsTheLastDateAndReportsTheField()
    {
        var (model, _) = Create();
        await model.LoadAsync();
        model.SetFromDate("2026-06-01");

        model.SetFromDate("sometime in June");

        Assert.AreEqual(new DateOnly(2026, 6, 1), model.FromDate);
        Assert.IsTrue(model.FieldErrors.ContainsKey("sim-from"));
    }

    [TestMethod]
    public async Task SetFromDate_EmptyText_ClearsTheBound()
    {
        var (model, _) = Create();
        await model.LoadAsync();
        model.SetFromDate("2026-06-01");

        model.SetFromDate("");

        Assert.IsNull(model.FromDate);
        Assert.IsFalse(model.FieldErrors.ContainsKey("sim-from"));
    }

    [TestMethod]
    public async Task Run_InvalidInvestment_KeepsThePreviousResultOnScreen()
    {
        var (model, _) = Create();
        await model.LoadAsync();
        var before = model.Result;
        model.Form.Investment = 0m;

        model.Run();

        Assert.AreSame(before, model.Result);
        Assert.IsTrue(model.FieldErrors.ContainsKey("sim-investment"));
        Assert.IsTrue(model.IsResultStale);
    }

    [TestMethod]
    public async Task IsResultStale_AfterAnInputChanges_IsTrueUntilRun()
    {
        var (model, _) = Create();
        await model.LoadAsync();

        model.Form.Investment = 500m;
        Assert.IsTrue(model.IsResultStale);

        model.Run();
        Assert.IsFalse(model.IsResultStale);
    }

    [TestMethod]
    public async Task SelectRange_ClearsTheCustomDatesAndRuns()
    {
        var (model, _) = Create();
        await model.LoadAsync();
        model.SetFromDate("2026-06-01");

        model.SelectRange(SimulatorRanges.All[1]);

        Assert.AreEqual("3M", model.Range.Label);
        Assert.IsNull(model.FromDate);
        Assert.IsNotNull(model.Result);
    }

    [TestMethod]
    public async Task SetSignals_ChangesTheSignalsVersion()
    {
        var (model, _) = Create();
        await model.LoadAsync();
        var version = model.SignalsVersion;

        model.SetSignals((StrategyKind.SmaCrossover, true));

        Assert.AreEqual(version + 1, model.SignalsVersion);
        Assert.IsTrue(model.Visibility.IsSignalShown(StrategyKind.SmaCrossover));
    }

    [TestMethod]
    public async Task ExportTradesAsync_NoResult_DoesNothing()
    {
        var (model, _) = Create();

        await model.ExportTradesAsync();

        Assert.IsNull(model.ExportError);
    }
}
