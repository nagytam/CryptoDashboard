using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Settings;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class DataSourceSelectionTests
{
    [TestMethod]
    public void HistorySources_NamesOnlyTheActiveDailySource()
    {
        var yahoo = new AppSettings(["BTCUSDT"], "Yahoo Finance", "Binance");
        var none = new AppSettings(["BTCUSDT"], "Nope", "Binance");

        CollectionAssert.AreEqual(new[] { "Yahoo Finance" }, DataSourceSelection.HistorySources(yahoo).Select(s => s.Name).ToArray());
        CollectionAssert.AreEqual(Array.Empty<string>(), DataSourceSelection.HistorySources(none).Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public void HistorySources_NamesTheBinanceDailySourceWhenItIsActive()
    {
        var binance = new AppSettings(["BTCUSDT"], "Binance Daily", "Binance");

        CollectionAssert.AreEqual(new[] { "Binance Daily" }, DataSourceSelection.HistorySources(binance).Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public void HistorySources_NamesTheCoinbaseDailySourceWhenItIsActive()
    {
        var coinbase = new AppSettings(["BTCUSDT"], "Coinbase Daily", "Binance");

        CollectionAssert.AreEqual(new[] { "Coinbase Daily" }, DataSourceSelection.HistorySources(coinbase).Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public void LiveSources_NamesOnlyTheActiveRealtimeSource()
    {
        var settings = new AppSettings(["BTCUSDT"], "Yahoo Finance", "Kraken");

        CollectionAssert.AreEqual(new[] { "Kraken" }, DataSourceSelection.LiveSources(settings).Select(s => s.Name).ToArray());
    }
}
