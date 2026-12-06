using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Portfolio;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class PortfolioTests
{
    private static Holding Held(string symbol, decimal amount, DateOnly? bought = null, decimal? price = null, string? note = null) =>
        new(Guid.NewGuid(), symbol, amount, bought, price, note);

    [TestMethod]
    public void Check_AValidHolding_HasNoProblems()
    {
        Assert.AreEqual(0, HoldingRules.Check(Held("BTCUSDT", 0.5m, new DateOnly(2024, 1, 2), 40000m)).Count);
    }

    [TestMethod]
    public void Check_ReportsEveryBrokenRule()
    {
        var problems = HoldingRules.Check(new Holding(Guid.NewGuid(), " ", 0m, null, -1m, new string('x', HoldingRules.MaxNoteLength + 1)));

        CollectionAssert.AreEqual(
            new[] { HoldingProblem.SymbolMissing, HoldingProblem.AmountNotPositive, HoldingProblem.CostPriceNegative, HoldingProblem.NoteTooLong },
            problems.ToArray());
    }

    [TestMethod]
    public void Value_MultipliesTheAmountByThePrice()
    {
        var prices = new Dictionary<string, HoldingPrice> { ["ETHUSDT"] = new(2000m, null, IsLive: true) };

        var lines = PortfolioValuation.Value([Held("ETHUSDT", 1.5m)], prices, null);

        Assert.AreEqual(HoldingStatus.Priced, lines[0].Status);
        Assert.AreEqual(3000m, lines[0].Value);
        Assert.IsNull(lines[0].Cost, "no cost price, so no cost");
        Assert.IsNull(lines[0].ProfitLoss);
    }

    [TestMethod]
    public void Value_WithACostPrice_ComputesCostAndProfitOrLoss()
    {
        var prices = new Dictionary<string, HoldingPrice> { ["BTCUSDT"] = new(50000m, new DateOnly(2024, 6, 1)) };

        var line = PortfolioValuation.Value([Held("BTCUSDT", 2m, price: 40000m)], prices, null)[0];

        Assert.AreEqual(80000m, line.Cost);
        Assert.AreEqual(20000m, line.ProfitLoss);
    }

    [TestMethod]
    public void Value_CostInAnotherCurrency_IsConvertedAtThePurchaseDateRate()
    {
        var prices = new Dictionary<string, HoldingPrice> { ["NESN.SW"] = new(120m, new DateOnly(2024, 6, 1)) };
        var euro = new ExchangeRateHistory("EUR", "USD", "Euro",
        [
            new ExchangeRatePoint(new DateOnly(2024, 1, 1), 1.00m),
            new ExchangeRatePoint(new DateOnly(2024, 6, 1), 1.10m),
        ]);
        var holding = new Holding(Guid.NewGuid(), "NESN.SW", 2m, new DateOnly(2024, 6, 1), 100m, null, Kind: HoldingKind.Stock, Currency: "EUR");

        var line = PortfolioValuation.Value([holding], prices, null, [euro], new DateOnly(2024, 6, 1))[0];

        Assert.AreEqual(220m, line.Cost, "200 euros at 1.10 dollars");
        Assert.AreEqual(20m, line.ProfitLoss);
    }

    [TestMethod]
    public void Value_CostWithoutAPurchaseDate_IsConvertedAtTheValuationDayRate()
    {
        var prices = new Dictionary<string, HoldingPrice> { ["NESN.SW"] = new(120m, new DateOnly(2024, 6, 1)) };
        var euro = new ExchangeRateHistory("EUR", "USD", "Euro",
        [
            new ExchangeRatePoint(new DateOnly(2024, 1, 1), 1.00m),
            new ExchangeRatePoint(new DateOnly(2024, 6, 1), 1.10m),
        ]);
        var holding = new Holding(Guid.NewGuid(), "NESN.SW", 2m, null, 100m, null, Kind: HoldingKind.Stock, Currency: "EUR");

        var line = PortfolioValuation.Value([holding], prices, null, [euro], new DateOnly(2024, 6, 1))[0];

        Assert.AreEqual(220m, line.Cost);
    }

    [TestMethod]
    public void Value_CostWithoutAnExchangeRate_HasNoCostOrProfitOrLoss()
    {
        var prices = new Dictionary<string, HoldingPrice> { ["NESN.SW"] = new(120m, new DateOnly(2024, 6, 1)) };
        var holding = new Holding(Guid.NewGuid(), "NESN.SW", 2m, new DateOnly(2024, 6, 1), 100m, null, Kind: HoldingKind.Stock, Currency: "EUR");

        var line = PortfolioValuation.Value([holding], prices, null, [], new DateOnly(2024, 6, 1))[0];

        Assert.IsNull(line.Cost);
        Assert.IsNull(line.ProfitLoss);
    }

    [TestMethod]
    public void Check_AnIsinNeedsAValidCheckDigit()
    {
        var valid = new Holding(Guid.NewGuid(), "NESN.SW", 1m, null, null, null, Kind: HoldingKind.Stock, Isin: "US0378331005");
        var typo = valid with { Isin = "US0378331006" };

        Assert.AreEqual(0, HoldingRules.Check(valid).Count);
        CollectionAssert.AreEqual(new[] { HoldingProblem.IsinInvalid }, HoldingRules.Check(typo).ToArray());
    }

    [TestMethod]
    public void Check_ACurrencyIsAThreeLetterUpperCaseCode()
    {
        var lower = new Holding(Guid.NewGuid(), "BTCUSDT", 1m, null, 10m, null, Currency: "eur");

        CollectionAssert.AreEqual(new[] { HoldingProblem.CurrencyInvalid }, HoldingRules.Check(lower).ToArray());
        Assert.AreEqual(0, HoldingRules.Check(lower with { Currency = "EUR" }).Count);
    }

    [TestMethod]
    public void Value_WithoutAPrice_IsNoPriceAndLeftOutOfTheTotals()
    {
        var lines = PortfolioValuation.Value([Held("XRPUSDT", 10m)], new Dictionary<string, HoldingPrice>(), null);

        Assert.AreEqual(HoldingStatus.NoPrice, lines[0].Status);
        var summary = PortfolioValuation.Summarise(lines);
        Assert.AreEqual(0m, summary.Value);
        Assert.AreEqual(0, summary.PricedCount);
        Assert.AreEqual(1, summary.Count);
    }

    [TestMethod]
    public void Value_OnADateBeforeThePurchase_IsNotBoughtYet()
    {
        var prices = new Dictionary<string, HoldingPrice> { ["BTCUSDT"] = new(30000m, new DateOnly(2024, 3, 1)) };

        var line = PortfolioValuation.Value([Held("BTCUSDT", 1m, new DateOnly(2024, 6, 1))], prices, new DateOnly(2024, 3, 1))[0];

        Assert.AreEqual(HoldingStatus.NotBoughtYet, line.Status);
        Assert.IsNull(line.Value);
    }

    [TestMethod]
    public void Summarise_AddsOnlyPricedHoldingsAndTheirCost()
    {
        var prices = new Dictionary<string, HoldingPrice>
        {
            ["BTCUSDT"] = new(50000m, null, IsLive: true),
            ["ETHUSDT"] = new(2000m, null, IsLive: true),
        };
        var lines = PortfolioValuation.Value(
            [Held("BTCUSDT", 1m, price: 25000m), Held("ETHUSDT", 10m), Held("SOLUSDT", 5m)],
            prices,
            null);

        var summary = PortfolioValuation.Summarise(lines);

        Assert.AreEqual(70000m, summary.Value);
        Assert.AreEqual(25000m, summary.Cost, "only the BTC holding has a cost price");
        Assert.AreEqual(25000m, summary.ProfitLoss);
        Assert.AreEqual(2, summary.PricedCount);
        Assert.AreEqual(3, summary.Count);
    }

    [TestMethod]
    public void PriceOn_UsesTheCloseOfTheDayOrTheLastDayBefore()
    {
        var coin = new CoinHistory("BTCUSDT", "Bitcoin", [
            new CoinPrice(new DateOnly(2024, 1, 1), 1, 1, 1, 100m, 1),
            new CoinPrice(new DateOnly(2024, 1, 3), 1, 1, 1, 300m, 1),
        ]);

        Assert.AreEqual(100m, PortfolioValuation.PriceOn(coin, new DateOnly(2024, 1, 1))!.Price);
        Assert.AreEqual(100m, PortfolioValuation.PriceOn(coin, new DateOnly(2024, 1, 2))!.Price, "the 2nd has no candle");
        Assert.AreEqual(new DateOnly(2024, 1, 1), PortfolioValuation.PriceOn(coin, new DateOnly(2024, 1, 2))!.Date);
        Assert.IsNull(PortfolioValuation.PriceOn(coin, new DateOnly(2023, 12, 31)), "before the history starts");
    }

    [TestMethod]
    public void IsSameHolding_IgnoresTheIdButNotTheFields()
    {
        var first = Held("BTCUSDT", 0.5m, new DateOnly(2024, 1, 2), 40000m, "Cold");
        var copy = first with { Id = Guid.NewGuid() };

        Assert.IsTrue(HoldingRules.IsSameHolding(first, copy));
        Assert.IsFalse(HoldingRules.IsSameHolding(first, copy with { Amount = 0.6m }));
        Assert.IsFalse(HoldingRules.IsSameHolding(first, copy with { Note = null }));
        Assert.IsFalse(HoldingRules.IsSameHolding(first, copy with { CostPrice = null }));
        Assert.IsFalse(HoldingRules.IsSameHolding(first, copy with { Account = "Savings" }));
    }

    [TestMethod]
    public void Summarise_CountsTheHoldingsThatTheCostCovers()
    {
        var prices = new Dictionary<string, HoldingPrice>
        {
            ["BTCUSDT"] = new(50000m, null, IsLive: true),
            ["ETHUSDT"] = new(2000m, null, IsLive: true),
        };
        var lines = PortfolioValuation.Value(
            [Held("BTCUSDT", 1m, price: 25000m), Held("ETHUSDT", 10m)],
            prices,
            null);

        var summary = PortfolioValuation.Summarise(lines);

        // ETH is priced and counted in the value, but has no cost: the cost covers one of the two priced holdings.
        Assert.AreEqual(70000m, summary.Value);
        Assert.AreEqual(2, summary.PricedCount);
        Assert.AreEqual(1, summary.CostedCount);
    }
}
