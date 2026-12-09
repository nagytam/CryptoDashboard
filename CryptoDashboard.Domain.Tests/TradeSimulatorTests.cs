using CryptoDashboard.Domain.Simulation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class TradeSimulatorTests
{
    [TestMethod]
    public void BuyAndHold_BuysTheWholeInvestmentAtTheFirstOpen_AndMarksToMarketAtTheLastClose()
    {
        var result = TradeSimulator.Run(Candles.Closes(100m, 110m, 121m), null, 1000m, 0m, new BuyAndHoldStrategy());

        var trade = Assert.ContainsSingle(result.Trades);
        Assert.AreEqual(TradeSide.Buy, trade.Side);
        Assert.AreEqual(10m, trade.Quantity);
        Assert.AreEqual(1210m, result.FinalValue);
        Assert.AreEqual(21m, result.ReturnPercent);
    }

    [TestMethod]
    public void Fee_IsPaidOnTheTradedValue()
    {
        // 1% of 1000 is paid on the buy: 9.9 units are bought at 100. At 121 they are worth 1197.9, and selling them
        // pays 1% again, so the value is 1185.921 (the liquidation value, not the mark at the close).
        var result = TradeSimulator.Run(Candles.Closes(100m, 121m), null, 1000m, 0.01m, new BuyAndHoldStrategy());

        Assert.AreEqual(1185.921m, result.FinalValue);
    }

    [TestMethod]
    public void EquityCurve_EndsAtTheFinalValue_WhenInvested()
    {
        var result = TradeSimulator.Run(Candles.Closes(100m, 121m), null, 1000m, 0.01m, new BuyAndHoldStrategy());

        Assert.AreEqual(result.FinalValue, result.Equity[^1].Value);
    }

    [TestMethod]
    public void StrategyFlatAtTheStart_BuysOnlyWhenItBecomesInvested()
    {
        // Flat on day 0 (warm-up), invested from the close of day 1. The first trade is the buy at day 2's open,
        // not a buy on day 0 that is sold again on day 1.
        var candles = new[]
        {
            Candles.Day(0, 100m, 100m),
            Candles.Day(1, 100m, 100m),
            Candles.Day(2, 90m, 90m),
            Candles.Day(3, 80m, 80m),
        };

        var result = TradeSimulator.Run(candles, null, 1000m, 0m, new FixedStrategy(false, true, true, false));

        Assert.AreEqual(1, result.Trades.Count);
        Assert.AreEqual(TradeSide.Buy, result.Trades[0].Side);
        Assert.AreEqual(new DateOnly(2024, 1, 3), result.Trades[0].Date);
        Assert.AreEqual(90m, result.Trades[0].Price);
    }

    [TestMethod]
    public void StrategyChanges_ExecuteAtTheNextOpen_SellingAndBuyingAgain()
    {
        // Day 0 buys. The strategy stops wanting the coin after day 1, so day 2 sells at its open.
        // It wants the coin again from day 2, so day 3 buys back with the proceeds.
        var candles = new[]
        {
            Candles.Day(0, 100m, 100m),
            Candles.Day(1, 100m, 100m),
            Candles.Day(2, 90m, 90m),
            Candles.Day(3, 80m, 80m),
        };

        var result = TradeSimulator.Run(candles, null, 1000m, 0m, new FixedStrategy(true, false, true, false));

        Assert.AreEqual(3, result.Trades.Count);
        CollectionAssert.AreEqual(new[] { TradeSide.Buy, TradeSide.Sell, TradeSide.Buy }, result.Trades.Select(t => t.Side).ToArray());
        Assert.AreEqual(new DateOnly(2024, 1, 3), result.Trades[1].Date);
        Assert.AreEqual(90m, result.Trades[1].Price);
        Assert.AreEqual(11.25m, result.Trades[2].Quantity);
        Assert.AreEqual(900m, result.FinalValue);
    }

    [TestMethod]
    public void FromDate_StartsTheWindowOnTheFirstCandleOnOrAfterIt()
    {
        var result = TradeSimulator.Run(Candles.Closes(90m, 100m, 100m, 130m), new DateOnly(2024, 1, 3), 1000m, 0m, new BuyAndHoldStrategy());

        Assert.AreEqual(2, result.Equity.Count);
        Assert.AreEqual(new DateOnly(2024, 1, 3), result.Equity[0].Date);
        Assert.AreEqual(new DateOnly(2024, 1, 3), result.Trades[0].Date);
        Assert.AreEqual(1300m, result.FinalValue);
    }

    [TestMethod]
    public void WarmedUpStrategy_KeepsItsPositionAcrossTheWindowStart()
    {
        // The SMA strategy turns invested at the close of 2024-01-04 (close 20). The window starts the next day, so the
        // initial buy is at that day's open (30), the first price known to be after the decision. The decision is made on
        // the whole history: a history cut to the window would leave the averages unready and sell on the next day.
        var candles = Candles.Closes(10m, 10m, 10m, 20m, 30m, 40m);

        var result = TradeSimulator.Run(candles, new DateOnly(2024, 1, 5), 1000m, 0m, new SmaCrossoverStrategy(2, 3));

        var trade = Assert.ContainsSingle(result.Trades);
        Assert.AreEqual(TradeSide.Buy, trade.Side);
        Assert.AreEqual(new DateOnly(2024, 1, 5), trade.Date);
        Assert.AreEqual(30m, trade.Price);
        Assert.AreEqual(1333.33m, Math.Round(result.FinalValue, 2));
    }

    [TestMethod]
    public void FromDateAfterTheHistory_ReturnsNoTradesAndTheInitialInvestment()
    {
        var result = TradeSimulator.Run(Candles.Closes(100m), new DateOnly(2030, 1, 1), 1000m, 0m, new BuyAndHoldStrategy());

        Assert.IsEmpty(result.Trades);
        Assert.IsEmpty(result.Equity);
        Assert.AreEqual(1000m, result.FinalValue);
    }

    [TestMethod]
    public void MaxDrawdown_IsTheLargestFallFromAPeak()
    {
        // 10 units bought at 100 are worth 1000, then 500, then recover to 800.
        var result = TradeSimulator.Run(Candles.Closes(100m, 50m, 80m), null, 1000m, 0m, new BuyAndHoldStrategy());

        Assert.AreEqual(-50m, result.MaxDrawdownPercent);
        Assert.AreEqual(-20m, result.ReturnPercent);
    }

    [TestMethod]
    public void EquityCurve_HasOnePointPerCandleInTheWindow()
    {
        var result = TradeSimulator.Run(Candles.Closes(100m, 110m, 120m), null, 1000m, 0m, new BuyAndHoldStrategy());

        CollectionAssert.AreEqual(new[] { 1000m, 1100m, 1200m }, result.Equity.Select(p => p.Value).ToArray());
    }

    [TestMethod]
    [DataRow(0d)]
    [DataRow(-5d)]
    public void NonPositiveInvestment_IsRejected(double investment) =>
        Assert.ThrowsExactly<ArgumentException>(() => TradeSimulator.Run(Candles.Closes(100m), null, (decimal)investment, 0m, new BuyAndHoldStrategy()));

    [TestMethod]
    [DataRow(-0.01d)]
    [DataRow(1d)]
    public void FeeOutsideZeroToOneHundredPercent_IsRejected(double fee) =>
        Assert.ThrowsExactly<ArgumentException>(() => TradeSimulator.Run(Candles.Closes(100m), null, 1000m, (decimal)fee, new BuyAndHoldStrategy()));

    [TestMethod]
    public void NullArguments_AreRejected()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => TradeSimulator.Run(null!, null, 1000m, 0m, new BuyAndHoldStrategy()));
        Assert.ThrowsExactly<ArgumentNullException>(() => TradeSimulator.Run(Candles.Closes(100m), null, 1000m, 0m, null!));
    }
}
