using CryptoDashboard.Application.Portfolio;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class PortfolioCorrelationTests
{
    private static readonly DateOnly Start = new(2025, 1, 1);

    private static CoinHistory Coin(string symbol, Func<int, decimal> close, int days = 60)
    {
        var candles = Enumerable.Range(0, days)
            .Select(i => new CoinPrice(Start.AddDays(i), close(i), close(i), close(i), close(i), 1m))
            .ToList();
        return new CoinHistory(symbol, symbol, candles);
    }

    /// <summary>A series that grows by the same rate every day, so its daily return is that rate.</summary>
    private static CoinHistory Compounding(string symbol, decimal rate, int days = 60)
    {
        var closes = new List<decimal> { 100m };
        for (var i = 1; i < days; i++)
        {
            closes.Add(closes[^1] * (1m + rate));
        }

        return Coin(symbol, i => closes[i], days);
    }

    [TestMethod]
    public void Correlate_InstrumentThatMovesLikeTheHolding_IsPerfectlyCorrelated()
    {
        var holding = Coin("BTC", i => 100m + i * i);
        var instrument = Coin("ETH", i => 2m * (100m + i * i));

        var correlation = PortfolioCorrelation.Correlate([new WeightedHistory(holding, 1000m)], instrument, null);

        Assert.AreEqual(1m, correlation.Coefficient!.Value, 1e-9m);
        Assert.AreEqual(59, correlation.Observations);
    }

    [TestMethod]
    public void Correlate_InstrumentThatMovesOppositeToTheHolding_IsNegative()
    {
        // Alternating up and down days, in opposite phase.
        var holding = Coin("BTC", i => i % 2 == 0 ? 100m : 110m);
        var instrument = Coin("GLD", i => i % 2 == 0 ? 110m : 100m);

        var correlation = PortfolioCorrelation.Correlate([new WeightedHistory(holding, 1000m)], instrument, null);

        Assert.AreEqual(-1m, correlation.Coefficient!.Value, 1e-9m);
    }

    [TestMethod]
    public void MostNegative_PicksTheInstrumentWithTheLowestCorrelation()
    {
        var holding = Coin("BTC", i => i % 2 == 0 ? 100m : 110m);
        var same = Coin("ETH", i => i % 2 == 0 ? 100m : 111m);
        var opposite = Coin("GLD", i => i % 2 == 0 ? 110m : 100m);
        var unrelated = Coin("XAU", i => 100m + i * i);

        var best = PortfolioCorrelation.MostNegative([new WeightedHistory(holding, 1000m)], [same, opposite, unrelated], null);

        Assert.IsNotNull(best);
        Assert.AreEqual("GLD", best.Value.Instrument.Symbol);
        Assert.AreEqual(-1m, best.Value.Correlation.Coefficient!.Value, 1e-9m);
    }

    [TestMethod]
    public void MostNegative_NoInstrumentCanBeMeasured_IsNull()
    {
        var holding = Coin("BTC", i => 100m + i);
        var flat = Coin("USDT", _ => 1m);

        Assert.IsNull(PortfolioCorrelation.MostNegative([new WeightedHistory(holding, 1000m)], [flat], null));
        Assert.IsNull(PortfolioCorrelation.MostNegative([], [flat], null));
    }

    [TestMethod]
    public void BasketReturns_WeightsEachHoldingByItsValue()
    {
        // The first holding is worth three times the second, so its 10% a day counts three times as much as their 2%.
        var first = new WeightedHistory(Compounding("A", 0.10m), 3m);
        var second = new WeightedHistory(Compounding("B", 0.02m), 1m);

        var basket = PortfolioCorrelation.BasketReturns([first, second]);

        Assert.AreEqual(59, basket.Count);
        foreach (var (_, value) in basket)
        {
            Assert.AreEqual(0.08m, value, 1e-9m);
        }
    }

    [TestMethod]
    public void BasketReturns_HoldingWithNoValue_IsLeftOut()
    {
        var priced = new WeightedHistory(Compounding("A", 0.05m), 10m);
        var unpriced = new WeightedHistory(Compounding("B", -0.5m), 0m);

        var basket = PortfolioCorrelation.BasketReturns([priced, unpriced]);

        Assert.IsTrue(basket.All(point => Math.Abs(point.Return - 0.05m) < 1e-9m));
    }

    [TestMethod]
    public void Correlate_NoHoldings_HasNoCoefficient()
    {
        var instrument = Coin("ETH", i => 50m + i);

        var correlation = PortfolioCorrelation.Correlate([], instrument, null);

        Assert.IsNull(correlation.Coefficient);
        Assert.AreEqual(0, correlation.Observations);
    }

    [TestMethod]
    public void Correlate_WindowKeepsOnlyTheLastDays()
    {
        var holding = Coin("BTC", i => 100m + i * i);
        var instrument = Coin("ETH", i => 2m * (100m + i * i));

        var correlation = PortfolioCorrelation.Correlate([new WeightedHistory(holding, 1000m)], instrument, 10);

        Assert.AreEqual(10, correlation.Observations);
        Assert.AreEqual(1m, correlation.Coefficient!.Value, 1e-9m);
    }

    [TestMethod]
    public void Correlate_TooFewSharedDates_HasNoCoefficient()
    {
        var holding = Coin("BTC", i => 100m + i * i);
        var instrument = Coin("ETH", i => 50m + i, days: 3);

        var correlation = PortfolioCorrelation.Correlate([new WeightedHistory(holding, 1000m)], instrument, null);

        Assert.IsNull(correlation.Coefficient);
        Assert.AreEqual(2, correlation.Observations);
    }

    [TestMethod]
    [DataRow(null, CorrelationStrength.VeryWeak)]
    [DataRow(0.0, CorrelationStrength.VeryWeak)]
    [DataRow(-0.19, CorrelationStrength.VeryWeak)]
    [DataRow(0.2, CorrelationStrength.Weak)]
    [DataRow(-0.39, CorrelationStrength.Weak)]
    [DataRow(0.4, CorrelationStrength.Moderate)]
    [DataRow(-0.69, CorrelationStrength.Moderate)]
    [DataRow(0.7, CorrelationStrength.Strong)]
    [DataRow(-1.0, CorrelationStrength.Strong)]
    public void Strength_GradesTheSizeOfTheCoefficient(double? coefficient, CorrelationStrength expected)
    {
        Assert.AreEqual(expected, PortfolioCorrelation.Strength(coefficient.HasValue ? Math.Round((decimal)coefficient.Value, 2) : null));
    }
}
