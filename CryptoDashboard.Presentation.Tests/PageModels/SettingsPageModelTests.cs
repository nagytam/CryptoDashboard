using CryptoDashboard.Application.Settings;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.PageModels;
using CryptoDashboard.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests.PageModels;

[TestClass]
public class SettingsPageModelTests
{
    private static readonly CoinHistory Btc = new("BTCUSDT", "Bitcoin", Candles.Daily(new DateOnly(2026, 11, 30), 3));
    private static readonly CoinHistory Eth = new("ETHUSDT", "Ethereum", Candles.Daily(new DateOnly(2026, 11, 30), 3));

    private static (SettingsPageModel Model, FakeBrowser Browser) Create()
    {
        var browser = new FakeBrowser();
        var model = new SettingsPageModel(new FakePriceHistory(Btc, Eth), new SettingsStore(browser), new ThemeStore(browser));
        return (model, browser);
    }

    [TestMethod]
    public async Task LoadAsync_NothingStored_StartsWithTheDefaults()
    {
        var (model, _) = Create();

        await model.LoadAsync();

        Assert.IsTrue(model.Loaded);
        Assert.AreEqual(AppSettings.Defaults.DailySource, model.Current.DailySource);
        Assert.IsTrue(model.IsDefaultCoins);
        Assert.IsTrue(model.SourcesAreDefault);
        Assert.AreEqual(AppTheme.Default, model.Theme);
        Assert.AreEqual(2, model.Available.Count);
    }

    [TestMethod]
    public async Task ToggleCoinAsync_RemovingACoin_SavesTheRestOfTheSelection()
    {
        var (model, browser) = Create();
        await model.LoadAsync();

        await model.ToggleCoinAsync("SOLUSDT", true);
        await model.ToggleCoinAsync("ETHUSDT", false);

        Assert.IsFalse(model.IsSelected("ETHUSDT"));
        Assert.IsTrue(model.IsSelected("SOLUSDT"));
        Assert.IsTrue(browser.Storage.ContainsKey("cryptodashboard.settings"));
    }

    [TestMethod]
    public async Task IsLastSelected_OnlyTheOneSelectedCoin_IsTrue()
    {
        var (model, _) = Create();
        await model.LoadAsync();

        await model.ToggleCoinAsync("ETHUSDT", false);
        await model.ToggleCoinAsync("SOLUSDT", false);

        Assert.AreEqual(1, model.Current.Coins.Count);
        var only = model.Current.Coins[0];
        Assert.IsTrue(model.IsLastSelected(only));
    }

    [TestMethod]
    public async Task SelectDailySourceAsync_SavesTheSourceAndTheSourcesAreNoLongerDefault()
    {
        var (model, browser) = Create();
        await model.LoadAsync();
        var other = DataSources.Of(DataSourceKind.Daily).First(source => source.Name != AppSettings.Defaults.DailySource).Name;

        await model.SelectDailySourceAsync(other);

        Assert.AreEqual(other, model.Current.DailySource);
        Assert.IsFalse(model.SourcesAreDefault);
        Assert.IsTrue(browser.Storage["cryptodashboard.settings"].Contains(other));
    }

    [TestMethod]
    public async Task ResetSourcesAsync_ChangedSource_RestoresTheDefaultAndKeepsTheCoins()
    {
        var (model, _) = Create();
        await model.LoadAsync();
        await model.ToggleCoinAsync("ETHUSDT", false);
        var other = DataSources.Of(DataSourceKind.Daily).First(source => source.Name != AppSettings.Defaults.DailySource).Name;
        await model.SelectDailySourceAsync(other);

        await model.ResetSourcesAsync();

        Assert.IsTrue(model.SourcesAreDefault);
        Assert.AreEqual(AppSettings.Defaults.DailySource, model.Current.DailySource);
        Assert.IsFalse(model.IsSelected("ETHUSDT"), "resetting the sources must not change the coins");
    }

    [TestMethod]
    public async Task SelectThemeAsync_SavesTheTheme()
    {
        var (model, _) = Create();
        await model.LoadAsync();

        await model.SelectThemeAsync(AppTheme.Dark);

        Assert.AreEqual(AppTheme.Dark, model.Theme);
        Assert.IsNull(model.Error);
    }

    [TestMethod]
    public async Task SelectDailySourceAsync_BrowserRefusesTheWrite_KeepsThePreviousSettingAndShowsTheError()
    {
        var (model, browser) = Create();
        await model.LoadAsync();
        var other = DataSources.Of(DataSourceKind.Daily).First(source => source.Name != AppSettings.Defaults.DailySource).Name;
        browser.RefuseWrites = true;

        await model.SelectDailySourceAsync(other);

        Assert.AreEqual(AppSettings.Defaults.DailySource, model.Current.DailySource);
        Assert.IsNotNull(model.Error);
    }

    [TestMethod]
    public async Task TabForKey_ArrowKeysWrapAndHomeAndEndJump()
    {
        var (model, _) = Create();
        await model.LoadAsync();

        Assert.AreEqual(SettingsTab.DataSources, model.TabForKey("ArrowRight"));
        Assert.AreEqual(SettingsTab.Appearance, model.TabForKey("End"));
        Assert.AreEqual(SettingsTab.Coins, model.TabForKey("ArrowRight"), "the arrow keys wrap around");
        Assert.AreEqual(SettingsTab.Appearance, model.TabForKey("ArrowLeft"), "the arrow keys wrap around");
        Assert.AreEqual(SettingsTab.Coins, model.TabForKey("Home"));
        Assert.AreEqual(SettingsTab.Coins, model.Tab);
    }

    [TestMethod]
    public async Task TabForKey_OtherKeysAndTheCurrentTab_ChangeNothing()
    {
        var (model, _) = Create();
        await model.LoadAsync();

        Assert.IsNull(model.TabForKey("Enter"));
        Assert.IsNull(model.TabForKey("Home"), "Home on the first tab is already there");
        Assert.AreEqual(SettingsTab.Coins, model.Tab);
    }

    [TestMethod]
    public void InputId_SameSourceNameInTwoKinds_GivesTwoIds()
    {
        var daily = new DataSource("Yahoo Finance", "https://finance.yahoo.com/", DataSourceKind.Daily);
        var realtime = daily with { Kind = DataSourceKind.Realtime };

        Assert.AreEqual("daily-Yahoo-Finance", SettingsPageModel.InputId(daily));
        Assert.AreNotEqual(SettingsPageModel.InputId(daily), SettingsPageModel.InputId(realtime));
    }
}
