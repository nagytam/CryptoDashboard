using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Settings;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class AppSettingsTests
{
    private static readonly CoinPrice Candle = new(new DateOnly(2024, 1, 1), 1m, 1m, 1m, 1m, 1m);

    [TestMethod]
    public void Defaults_AreBitcoinEthereumAndSolana()
    {
        CollectionAssert.AreEqual(new[] { "BTCUSDT", "ETHUSDT", "SOLUSDT" }, AppSettings.Defaults.Coins.ToArray());
    }

    [TestMethod]
    public void Normalize_CleansTheSymbols()
    {
        var settings = AppSettings.Normalize([" xrpusdt ", "XRPUSDT", "", "  ", "adausdt"]);

        CollectionAssert.AreEqual(new[] { "XRPUSDT", "ADAUSDT" }, settings.Coins.ToArray());
    }

    [TestMethod]
    public void Normalize_FallsBackToDefaultsWhenNothingIsSelected()
    {
        Assert.AreEqual(AppSettings.Defaults, AppSettings.Normalize([]));
        Assert.AreEqual(AppSettings.Defaults, AppSettings.Normalize(null));
        Assert.AreEqual(AppSettings.Defaults, AppSettings.Normalize([" "]));
    }

    [TestMethod]
    public void Defaults_UseYahooFinanceAndBinance()
    {
        CollectionAssert.AreEqual(new[] { "Yahoo Finance", "Binance" }, AppSettings.Defaults.DataSources.ToArray());
    }

    [TestMethod]
    public void Normalize_KeepsYahooFinanceAsASelectableSource()
    {
        var settings = AppSettings.Normalize(null, ["Yahoo Finance"]);

        CollectionAssert.AreEqual(new[] { "Yahoo Finance" }, settings.DataSources.ToArray());
    }

    [TestMethod]
    public void Normalize_KeepsTheKnownDataSourcesWithoutDuplicates()
    {
        var settings = AppSettings.Normalize(null, ["Kraken", "Coinbase", "Kraken", "Nope", ""]);

        CollectionAssert.AreEqual(new[] { "Kraken", "Coinbase" }, settings.DataSources.ToArray());
    }

    [TestMethod]
    public void Normalize_FallsBackToTheDefaultsWhenNoKnownDataSourceIsSelected()
    {
        CollectionAssert.AreEqual(AppSettings.Defaults.DataSources.ToArray(), AppSettings.Normalize(null, []).DataSources.ToArray());
        CollectionAssert.AreEqual(AppSettings.Defaults.DataSources.ToArray(), AppSettings.Normalize(null, ["Nope"]).DataSources.ToArray());
    }

    [TestMethod]
    public void Selected_ShowsOnlyTheChosenCoinsThatHaveCandles()
    {
        var coins = new[]
        {
            new CoinHistory("BTCUSDT", "Bitcoin", [Candle]),
            new CoinHistory("XRPUSDT", "XRP", [Candle]),
            new CoinHistory("ADAUSDT", "Cardano", []),
            new CoinHistory("DOGEUSDT", "Dogecoin", [Candle]),
        };

        var shown = DisplayedCoins.Selected(coins, ["DOGEUSDT", "ADAUSDT", "XRPUSDT"]).Select(c => c.Symbol).ToArray();

        CollectionAssert.AreEqual(new[] { "XRPUSDT", "DOGEUSDT" }, shown);
    }
}
