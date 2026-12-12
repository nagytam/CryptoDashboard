using CryptoDashboard.Application.Prices;
using CryptoDashboard.Components;
using CryptoDashboard.Domain.Portfolio;
using CryptoDashboard.PageModels;
using CryptoDashboard.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests.PageModels;

[TestClass]
public class PortfolioPageModelTests
{
    private static readonly DateOnly PurchaseDay = new(2026, 1, 15);

    private sealed record Page(PortfolioPageModel Model, FakeBrowser Browser, PersonalData Data);

    private static Page Create(FakeBrowser? browser = null)
    {
        browser ??= new FakeBrowser();
        var data = new PersonalData(browser);
        var feed = new LivePriceService([]);
        var model = new PortfolioPageModel(
            data,
            new SettingsStore(browser),
            new FakePriceHistory(),
            new FakeStockMarket(),
            feed,
            new RealtimeSubscriptions(feed),
            new FakeExchangeRates(),
            new FakeRiskFreeRates(),
            new CurrencyStore(browser),
            new BrowserFiles(browser),
            TimeProvider.System);
        return new Page(model, browser, data);
    }

    /// <summary>A draft for a custom fund, which needs no price history.</summary>
    private static HoldingDraft CustomFund(string name = "Index fund") => new(
        EditingId: null,
        Symbol: "",
        Amount: 2m,
        PurchaseDate: PurchaseDay,
        CostPrice: 100m,
        Note: "",
        Kind: HoldingKind.Fund,
        Custom: true,
        Name: name,
        ManualPrice: 110m,
        Currency: "USD");

    [TestMethod]
    public async Task SaveAsync_CoinNotChosen_ReportsTheProblemAndStoresNothing()
    {
        var (model, _, data) = Create();

        await model.SaveAsync(new HoldingDraft(null, "", 2m, PurchaseDay, 100m, ""));

        Assert.IsTrue(model.FormErrors.Count > 0);
        Assert.AreEqual(0, data.Holdings.Count);
    }

    [TestMethod]
    public async Task SaveAsync_ValidCustomHolding_StoresTheHoldingAndClearsTheForm()
    {
        var (model, browser, data) = Create();

        await model.SaveAsync(CustomFund());

        Assert.AreEqual(0, model.FormErrors.Count);
        Assert.AreEqual(1, data.Holdings.Count);
        Assert.AreEqual("Index fund", data.Holdings[0].Name);
        Assert.IsTrue(browser.Storage.ContainsKey("cryptodashboard.holdings"));
        Assert.IsFalse(model.StoreWarning);
    }

    [TestMethod]
    public async Task SaveAsync_BrowserRefusesTheWrite_ShowsTheStoreWarning()
    {
        var browser = new FakeBrowser { RefuseWrites = true };
        var (model, _, _) = Create(browser);

        await model.SaveAsync(CustomFund());

        Assert.IsTrue(model.StoreWarning);
    }

    [TestMethod]
    public async Task SaveAsync_EditingAHolding_ReplacesItWithTheSameId()
    {
        var (model, _, data) = Create();
        await model.SaveAsync(CustomFund("Old name"));
        var existing = data.Holdings[0];
        model.BeginEdit(existing);

        await model.SaveAsync(CustomFund("New name") with { EditingId = existing.Id });

        Assert.AreEqual(1, data.Holdings.Count);
        Assert.AreEqual(existing.Id, data.Holdings[0].Id);
        Assert.AreEqual("New name", data.Holdings[0].Name);
        Assert.IsNull(model.Editing);
    }

    [TestMethod]
    public async Task DeleteAsync_NotConfirmed_KeepsTheHolding()
    {
        var (model, browser, data) = Create();
        await model.SaveAsync(CustomFund());
        browser.Answer = false;

        await model.DeleteAsync(data.Holdings[0].Id);

        Assert.AreEqual(1, data.Holdings.Count);
        Assert.AreEqual(1, browser.Confirmations.Count, "the visitor was asked");
    }

    [TestMethod]
    public async Task DeleteAsync_Confirmed_RemovesTheHoldingAndItsTarget()
    {
        var (model, _, data) = Create();
        await model.SaveAsync(CustomFund());
        var id = data.Holdings[0].Id;
        await model.SetTargetAsync(id, 40m);

        await model.DeleteAsync(id);

        Assert.AreEqual(0, data.Holdings.Count);
        Assert.AreEqual(0, data.Targets.Count, "a target of a holding that is gone is dropped");
    }

    [TestMethod]
    public async Task SetTargetAsync_OutOfRange_IsKeptBetweenZeroAndAHundred()
    {
        var (model, _, data) = Create();
        await model.SaveAsync(CustomFund());
        var id = data.Holdings[0].Id;

        await model.SetTargetAsync(id, 150m);

        Assert.AreEqual(100m, data.Targets.Single(target => target.HoldingId == id).Percent);
    }

    [TestMethod]
    public async Task AddIncomeAsync_MissingDate_ReturnsFalseAndStoresNothing()
    {
        var (model, _, data) = Create();

        var added = await model.AddIncomeAsync(new IncomeDraft(Guid.NewGuid(), null, 5m, IncomeKind.Dividend, ""));

        Assert.IsFalse(added);
        Assert.IsTrue(model.IncomeErrors.Count > 0);
        Assert.AreEqual(0, data.Income.Count);
    }

    [TestMethod]
    public void BeginEdit_ThenResetForm_SelectsAndClearsTheEditedHolding()
    {
        var (model, _, _) = Create();
        var holding = new Holding(Guid.NewGuid(), "BTCUSDT", 1m, PurchaseDay, null, null);

        model.BeginEdit(holding);
        Assert.AreSame(holding, model.Editing);

        model.ResetForm();
        Assert.IsNull(model.Editing);
    }

    [TestMethod]
    public void ValuationChanged_DateModeWithoutADate_StartsFromADate()
    {
        var (model, _, _) = Create();
        model.Mode = "date";

        model.ValuationChanged();

        Assert.IsNotNull(model.AsOfDate);
    }

    [TestMethod]
    public void ConversionNote_ValuesInDollars_IsNull()
    {
        var (model, _, _) = Create();

        Assert.IsNull(model.ConversionNote);
    }
}
