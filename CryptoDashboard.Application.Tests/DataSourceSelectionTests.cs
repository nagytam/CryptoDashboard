using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Settings;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class DataSourceSelectionTests
{
    [TestMethod]
    public void HistorySources_NamesYahooFinanceOnlyWhenItIsSelected()
    {
        var selected = new AppSettings(["BTCUSDT"], ["Yahoo Finance", "Binance"]);
        var notSelected = new AppSettings(["BTCUSDT"], ["Binance"]);

        CollectionAssert.AreEqual(new[] { "Yahoo Finance" }, DataSourceSelection.HistorySources(selected).Select(s => s.Name).ToArray());
        CollectionAssert.AreEqual(Array.Empty<string>(), DataSourceSelection.HistorySources(notSelected).Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public void LiveSources_NamesOnlyTheSelectedExchanges()
    {
        var settings = new AppSettings(["BTCUSDT"], ["Yahoo Finance", "Kraken", "Binance"]);

        CollectionAssert.AreEqual(new[] { "Binance", "Kraken" }, DataSourceSelection.LiveSources(settings).Select(s => s.Name).ToArray());
    }
}
