using CryptoDashboard.Domain.Treasuries;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class BitcoinTreasuryTests
{
    private static readonly DateOnly Day1 = new(2026, 12, 15);
    private static readonly DateOnly Day2 = new(2026, 12, 16);

    private static BitcoinTreasuryCompanyDay Company(
        DateOnly date, string symbol, decimal holdings, decimal? entry = null, decimal? current = null, decimal? marketCap = null) =>
        new(date, symbol, $"Company {symbol}", "US", holdings, entry, current, null, "NASDAQ", "USD", null, marketCap, null, null, null, null);

    [TestMethod]
    public void Derived_CostUnrealizedGainPriceAndMnav()
    {
        var row = Company(Day2, "MSTR.US", 1_000m, entry: 60_000_000m, current: 100_000_000m, marketCap: 150_000_000m);

        Assert.AreEqual(60_000m, row.AverageCostUsd);
        Assert.AreEqual(66.6667m, decimal.Round(row.UnrealizedGainPercent!.Value, 4));
        Assert.AreEqual(100_000m, row.BitcoinPriceUsd);
        Assert.AreEqual(1.5m, row.MarketToNav);
    }

    [TestMethod]
    public void Derived_UnknownCostOrValueStaysNull()
    {
        var noCost = Company(Day2, "CEPO.US", 30_000m, entry: null, current: 1_000_000_000m, marketCap: 900_000_000m);
        var noValue = Company(Day2, "XYZ.US", 10m, entry: 1m, current: null, marketCap: 5m);

        Assert.IsNull(noCost.AverageCostUsd);
        Assert.IsNull(noCost.UnrealizedGainPercent);
        Assert.IsNull(noValue.MarketToNav);
        Assert.IsNull(noValue.BitcoinPriceUsd);
    }

    [TestMethod]
    public void Latest_KeepsTheNewestRowPerCompanyLargestHoldingFirst()
    {
        var rows = new[]
        {
            Company(Day1, "A", 100m),
            Company(Day2, "A", 150m),
            Company(Day2, "B", 500m),
            Company(Day1, "C", 500m),
        };

        var latest = BitcoinTreasuryMetrics.Latest(rows);

        CollectionAssert.AreEqual(new[] { "B", "C", "A" }, latest.Select(row => row.Symbol).ToArray());
        Assert.AreEqual(150m, latest.Single(row => row.Symbol == "A").Holdings);
    }

    [TestMethod]
    public void HoldingsChange_IsTheDifferenceToThePreviousRow()
    {
        var rows = new[] { Company(Day1, "A", 100m), Company(Day2, "A", 150m) };

        Assert.AreEqual(50m, BitcoinTreasuryMetrics.HoldingsChange(rows));
        Assert.IsNull(BitcoinTreasuryMetrics.HoldingsChange(rows.Take(1)));
    }

    [TestMethod]
    public void Summarize_TotalsAndMedianOfTheKnownMnav()
    {
        var latest = new[]
        {
            Company(Day2, "A", 100m, current: 1_000m, marketCap: 2_000m) with { SupplyShare = 1m },
            Company(Day2, "B", 300m, current: 3_000m, marketCap: 3_000m) with { SupplyShare = 2m },
            Company(Day2, "C", 50m, current: null, marketCap: 9_999m),
            Company(Day2, "D", 10m, current: 100m, marketCap: 400m),
        };

        var summary = BitcoinTreasuryMetrics.Summarize(latest);

        Assert.AreEqual(4, summary.Companies);
        Assert.AreEqual(460m, summary.TotalHoldings);
        Assert.AreEqual(4_100m, summary.TotalValueUsd);
        Assert.AreEqual(3m, summary.TotalSupplyShare);
        // The mNAVs are 2, 1 and 4 (C has no value): the median of 1, 2 and 4 is 2.
        Assert.AreEqual(2m, summary.MedianMarketToNav);
    }
}
