using CryptoDashboard.Domain.Portfolio;
using CryptoDashboard.Domain.Stocks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class HoldingPriceCurrencyTests
{
    private static Holding Feed(string symbol, HoldingKind kind) =>
        new(Guid.NewGuid(), symbol, 1m, null, null, null, Kind: kind);

    [TestMethod]
    public void StockCurrencies_FollowsTheExchangeSuffix()
    {
        Assert.AreEqual("CHF", StockCurrencies.Of("NESN.SW"));
        Assert.AreEqual("HUF", StockCurrencies.Of("OTP.BD"));
        Assert.AreEqual("USD", StockCurrencies.Of("AAPL"));
    }

    [TestMethod]
    public void PriceCurrency_IsTheExchangeCurrencyOfAStockAndDollarsOtherwise()
    {
        Assert.AreEqual("CHF", HoldingRules.PriceCurrency(Feed("NESN.SW", HoldingKind.Stock)));
        Assert.AreEqual("USD", HoldingRules.PriceCurrency(Feed("BTCUSDT", HoldingKind.Coin)));
        Assert.AreEqual("USD", HoldingRules.PriceCurrency(new Holding(Guid.NewGuid(), "", 1m, null, null, null, Name: "Fund", Kind: HoldingKind.Fund)));
    }

    [TestMethod]
    public void PriceCurrency_OfACustomHoldingIsItsOwnCurrency()
    {
        var franc = new Holding(Guid.NewGuid(), "", 1m, null, null, null, Name: "Fund", ManualPrice: 10m, Currency: "CHF", Kind: HoldingKind.Fund);

        Assert.AreEqual("CHF", HoldingRules.PriceCurrency(franc));
    }

    [TestMethod]
    public void Suggestions_AreDistinctTrimmedAndSorted()
    {
        var suggestions = HoldingRules.Suggestions(["SIX", " six ", "", null, "BSE", "Nasdaq", "  "]);

        CollectionAssert.AreEqual(new[] { "BSE", "Nasdaq", "SIX" }, suggestions.ToArray());
    }
}
