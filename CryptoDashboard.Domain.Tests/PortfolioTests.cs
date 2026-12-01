using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Portfolio;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class PortfolioValuationTests
{
    private static readonly CoinHistory Btc = new("BTCUSDT", "Bitcoin",
    [
        new CoinPrice(new DateOnly(2026, 1, 1), 0, 0, 0, 100m, 0),
        new CoinPrice(new DateOnly(2026, 1, 3), 0, 0, 0, 120m, 0),
    ]);

    [TestMethod]
    public void ValueOn_PricesEachHoldingAtTheCloseOfTheDay()
    {
        var holdings = new[] { new Holding("BTC", 2m, 150m) };

        var valuation = PortfolioValuation.ValueOn(holdings, [Btc], new DateOnly(2026, 1, 3));

        Assert.AreEqual(240m, valuation.TotalUsd);
        Assert.AreEqual(150m, valuation.CostUsd);
        Assert.AreEqual(90m, valuation.GainUsd);
    }

    [TestMethod]
    public void ValueOn_UsesTheNewestCandleOnOrBeforeTheDay()
    {
        var valuation = PortfolioValuation.ValueOn([new Holding("BTC", 1m, null)], [Btc], new DateOnly(2026, 1, 2));

        Assert.AreEqual(100m, valuation.TotalUsd);
    }

    [TestMethod]
    public void ValueOn_BeforeTheFirstCandle_ReportsTheSymbolAsUnpriced()
    {
        var valuation = PortfolioValuation.ValueOn([new Holding("BTC", 1m, null)], [Btc], new DateOnly(2025, 12, 31));

        Assert.IsEmpty(valuation.Lines);
        Assert.AreEqual(0m, valuation.TotalUsd);
        CollectionAssert.AreEqual(new[] { "BTC" }, valuation.UnpricedSymbols.ToList());
    }

    [TestMethod]
    public void ValueOn_WithoutAnyCost_HasNoCostOrGain()
    {
        var valuation = PortfolioValuation.ValueOn([new Holding("BTC", 1m, null)], [Btc], new DateOnly(2026, 1, 3));

        Assert.IsNull(valuation.CostUsd);
        Assert.IsNull(valuation.GainUsd);
    }

    [TestMethod]
    public void ValueOn_MatchesSymbolsWithoutCase()
    {
        var valuation = PortfolioValuation.ValueOn([new Holding("btc", 1m, null)], [Btc], new DateOnly(2026, 1, 3));

        Assert.AreEqual(120m, valuation.TotalUsd);
    }
}

[TestClass]
public class CurrencyListTests
{
    private static readonly IReadOnlyList<ExchangeRateHistory> Series =
    [
        new ExchangeRateHistory("EUR", "USD", "Euro", [new ExchangeRatePoint(new DateOnly(2026, 11, 20), 1.1m)]),
        new ExchangeRateHistory("USD", "JPY", "Yen", [new ExchangeRatePoint(new DateOnly(2026, 11, 24), 150m)]),
    ];

    [TestMethod]
    public void Currencies_ListsEveryCodeWithUsdOnceInAlphabeticalOrder()
    {
        CollectionAssert.AreEqual(new[] { "EUR", "JPY", "USD" }, CurrencyConversion.Currencies(Series).ToList());
    }

    [TestMethod]
    public void LatestDate_IsTheNewestRateDayOfAnySeries()
    {
        Assert.AreEqual(new DateOnly(2026, 11, 24), CurrencyConversion.LatestDate(Series));
        Assert.IsNull(CurrencyConversion.LatestDate([]));
    }
}
