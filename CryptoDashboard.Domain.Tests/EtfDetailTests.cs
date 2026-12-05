using CryptoDashboard.Domain.Etf;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class EtfDetailTests
{
    private static readonly DateOnly Day = new(2026, 12, 4);

    [TestMethod]
    public void ShareOfTotal_IsTheFundsDollarVolumeOfTheDayTotal()
    {
        IReadOnlyList<SpotBitcoinEtfDay> rows =
        [
            new(Day, "IBIT", 10m, 300m),
            new(Day, "FBTC", 10m, 100m),
        ];

        Assert.AreEqual(75m, SpotBitcoinEtfMetrics.ShareOfTotal(rows, "IBIT", Day));
    }

    [TestMethod]
    public void ShareOfTotal_IsMissingForAFundWithoutARowThatDay()
    {
        IReadOnlyList<SpotBitcoinEtfDay> rows = [new(Day, "IBIT", 10m, 300m)];

        Assert.IsNull(SpotBitcoinEtfMetrics.ShareOfTotal(rows, "FBTC", Day));
    }

    [TestMethod]
    public void AverageDollarVolume_AveragesTheLastRowsOnly()
    {
        IReadOnlyList<SpotBitcoinEtfDay> rows =
        [
            new(Day.AddDays(-2), "IBIT", 1m, 10m),
            new(Day.AddDays(-1), "IBIT", 1m, 20m),
            new(Day, "IBIT", 1m, 30m),
        ];

        Assert.AreEqual(25m, SpotBitcoinEtfMetrics.AverageDollarVolume(rows, 2));
        Assert.AreEqual(20m, SpotBitcoinEtfMetrics.AverageDollarVolume(rows, 30));
        Assert.IsNull(SpotBitcoinEtfMetrics.AverageDollarVolume([], 5));
    }
}
