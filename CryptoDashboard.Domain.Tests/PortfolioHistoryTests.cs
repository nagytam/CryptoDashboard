using CryptoDashboard.Domain.Portfolio;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class PortfolioHistoryTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);

    /// <summary>A coin whose close on day n after the start is <paramref name="close"/>(n).</summary>
    private static CoinHistory Coin(string symbol, int days, Func<int, decimal> close) =>
        new(symbol, symbol, Enumerable.Range(0, days)
            .Select(day => new CoinPrice(Start.AddDays(day), 0m, 0m, 0m, close(day), 0m))
            .ToList());

    private static Holding Held(string symbol, decimal amount, DateOnly? bought = null) =>
        new(Guid.NewGuid(), symbol, amount, bought, null, null);

    [TestMethod]
    public void Build_ValuesEachDayAtItsClose()
    {
        var feed = new Dictionary<string, CoinHistory> { ["BTCUSDT"] = Coin("BTCUSDT", 5, day => 10m + day) };

        var points = PortfolioHistory.Build([Held("BTCUSDT", 2m)], feed, [], Start.AddDays(4));

        CollectionAssert.AreEqual(
            new[] { 20m, 22m, 24m, 26m, 28m },
            points.Select(point => point.Value).ToArray());
        Assert.AreEqual(Start, points[0].Date);
        Assert.AreEqual(Start.AddDays(4), points[^1].Date);
    }

    [TestMethod]
    public void Build_LeavesAHoldingOutOfTheDaysBeforeItWasBought()
    {
        var feed = new Dictionary<string, CoinHistory> { ["BTCUSDT"] = Coin("BTCUSDT", 5, day => 10m) };

        var points = PortfolioHistory.Build([Held("BTCUSDT", 1m, Start.AddDays(2))], feed, [], Start.AddDays(4));

        Assert.AreEqual(3, points.Count);
        Assert.AreEqual(Start.AddDays(2), points[0].Date);
    }

    [TestMethod]
    public void Build_AddsTheHoldingsOfEveryCoin()
    {
        var feed = new Dictionary<string, CoinHistory>
        {
            ["BTCUSDT"] = Coin("BTCUSDT", 3, _ => 100m),
            ["ETHUSDT"] = Coin("ETHUSDT", 3, _ => 50m),
        };

        var points = PortfolioHistory.Build([Held("BTCUSDT", 1m), Held("ETHUSDT", 2m)], feed, [], Start.AddDays(2));

        Assert.IsTrue(points.All(point => point.Value == 200m));
    }

    [TestMethod]
    public void Build_LeavesOutACustomHolding()
    {
        var custom = new Holding(Guid.NewGuid(), "", 1m, null, null, null, Kind: HoldingKind.Fund, Name: "Fund", ManualPrice: 5m);

        var points = PortfolioHistory.Build([custom], new Dictionary<string, CoinHistory>(), [], Start.AddDays(2));

        Assert.AreEqual(0, points.Count);
    }

    [TestMethod]
    public void Build_SamplesALongHistoryAndKeepsTheLastDay()
    {
        var feed = new Dictionary<string, CoinHistory> { ["BTCUSDT"] = Coin("BTCUSDT", 3000, day => 1m + day) };
        var today = Start.AddDays(2999);

        var points = PortfolioHistory.Build([Held("BTCUSDT", 1m)], feed, [], today);

        Assert.IsTrue(points.Count <= PortfolioHistory.MaxPoints + 1, $"{points.Count} points");
        Assert.AreEqual(today, points[^1].Date);
        Assert.AreEqual(3000m, points[^1].Value);
    }

    [TestMethod]
    public void Build_IsEmptyWithoutAPricedHolding()
    {
        var points = PortfolioHistory.Build([Held("MISSING", 1m)], new Dictionary<string, CoinHistory>(), [], Start);

        Assert.AreEqual(0, points.Count);
    }
}
