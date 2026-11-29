using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class PriceSourcesTests
{
    [TestMethod]
    public void All_ListsTheHistorySourceAndEveryLiveFeed()
    {
        var names = PriceSources.All.Select(source => source.Name).ToList();

        CollectionAssert.AreEquivalent(
            new[] { "Yahoo Finance", "Binance Daily", "Coinbase Daily", "Binance", "Coinbase", "Kraken" },
            names);
    }

    [TestMethod]
    public void HasDailyHistory_IsTrueOnlyForTheEmbeddedHistorySource()
    {
        Assert.IsTrue(PriceSources.HasDailyHistory(PriceSources.YahooFinance));
        Assert.IsTrue(PriceSources.HasDailyHistory(PriceSources.BinanceDaily));
        Assert.IsTrue(PriceSources.HasDailyHistory(PriceSources.CoinbaseDaily));
        Assert.IsFalse(PriceSources.HasDailyHistory(new PriceSource("Binance", "https://www.binance.com/")));
    }
}
