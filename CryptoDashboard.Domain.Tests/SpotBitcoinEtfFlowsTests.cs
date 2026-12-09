using CryptoDashboard.Domain.Etf;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class SpotBitcoinEtfFlowsTests
{
    private static readonly DateOnly Day1 = new(2026, 12, 7);
    private static readonly DateOnly Day2 = new(2026, 12, 8);
    private static readonly DateOnly Day3 = new(2026, 12, 9);

    [TestMethod]
    public void Compute_NetFlowIsTheBitcoinChangeValuedAtTheLaterDayClose()
    {
        IReadOnlyList<SpotBitcoinEtfHolding> holdings =
        [
            new(Day1, "IBIT", 1_000m, 100m),
            new(Day2, "IBIT", 1_100m, 110m),
        ];
        var closes = new Dictionary<DateOnly, decimal> { [Day2] = 50_000m };

        var flows = SpotBitcoinEtfFlows.Compute(holdings, closes);

        Assert.AreEqual(1, flows.Count);
        Assert.AreEqual("IBIT", flows[0].Ticker);
        Assert.AreEqual(Day1, flows[0].From);
        Assert.AreEqual(Day2, flows[0].To);
        Assert.AreEqual(100m, flows[0].SharesChange);
        Assert.AreEqual(10m, flows[0].BitcoinChange);
        Assert.AreEqual(500_000m, flows[0].NetFlowUsd);
    }

    [TestMethod]
    public void Compute_AnOutflowIsNegative()
    {
        IReadOnlyList<SpotBitcoinEtfHolding> holdings =
        [
            new(Day1, "IBIT", 1_000m, 100m),
            new(Day2, "IBIT", 900m, 90m),
        ];

        var flow = SpotBitcoinEtfFlows.Compute(holdings, new Dictionary<DateOnly, decimal> { [Day2] = 40_000m }).Single();

        Assert.AreEqual(-10m, flow.BitcoinChange);
        Assert.AreEqual(-400_000m, flow.NetFlowUsd);
    }

    [TestMethod]
    public void Compute_TheFlowIsUnknownWhenTheCloseIsMissing()
    {
        IReadOnlyList<SpotBitcoinEtfHolding> holdings =
        [
            new(Day1, "IBIT", 1_000m, 100m),
            new(Day2, "IBIT", 1_000m, 105m),
        ];

        var flow = SpotBitcoinEtfFlows.Compute(holdings, new Dictionary<DateOnly, decimal>()).Single();

        Assert.AreEqual(5m, flow.BitcoinChange);
        Assert.IsNull(flow.NetFlowUsd);
    }

    [TestMethod]
    public void Compute_NeedsTwoSnapshotsOfAFund()
    {
        IReadOnlyList<SpotBitcoinEtfHolding> holdings = [new(Day1, "IBIT", 1_000m, 100m)];

        Assert.AreEqual(0, SpotBitcoinEtfFlows.Compute(holdings, new Dictionary<DateOnly, decimal>()).Count);
    }

    [TestMethod]
    public void Compute_KeepsEachFundSeparateAndPairsOnlyNeighbours()
    {
        IReadOnlyList<SpotBitcoinEtfHolding> holdings =
        [
            new(Day1, "IBIT", 1_000m, 100m),
            new(Day2, "IBIT", 1_000m, 101m),
            new(Day3, "IBIT", 1_000m, 99m),
            new(Day1, "FBTC", 500m, 50m),
            new(Day3, "FBTC", 500m, 52m),
        ];
        var closes = new Dictionary<DateOnly, decimal> { [Day2] = 10m, [Day3] = 10m };

        var flows = SpotBitcoinEtfFlows.Compute(holdings, closes);

        Assert.AreEqual(3, flows.Count);
        Assert.AreEqual(1m, flows.Single(flow => flow.Ticker == "IBIT" && flow.To == Day2).BitcoinChange);
        Assert.AreEqual(-2m, flows.Single(flow => flow.Ticker == "IBIT" && flow.To == Day3).BitcoinChange);
        Assert.AreEqual(2m, flows.Single(flow => flow.Ticker == "FBTC").BitcoinChange);
    }

    [TestMethod]
    public void Compute_ASecondSnapshotOfTheSameDayReplacesTheFirst()
    {
        IReadOnlyList<SpotBitcoinEtfHolding> holdings =
        [
            new(Day1, "IBIT", 1_000m, 100m),
            new(Day2, "IBIT", 1_000m, 101m),
            new(Day2, "IBIT", 1_000m, 103m),
        ];

        var flow = SpotBitcoinEtfFlows.Compute(holdings, new Dictionary<DateOnly, decimal> { [Day2] = 10m }).Single();

        Assert.AreEqual(3m, flow.BitcoinChange);
    }

    [TestMethod]
    public void TotalUsd_SumsTheKnownFlowsOnly()
    {
        IReadOnlyList<SpotBitcoinEtfFlow> flows =
        [
            new("IBIT", Day1, Day2, 0m, 10m, 500m),
            new("FBTC", Day1, Day2, 0m, 5m, null),
            new("ARKB", Day1, Day2, 0m, -4m, -200m),
        ];

        Assert.AreEqual(300m, SpotBitcoinEtfFlows.TotalUsd(flows));
        Assert.IsNull(SpotBitcoinEtfFlows.TotalUsd([new("FBTC", Day1, Day2, 0m, 5m, null)]));
    }
}
