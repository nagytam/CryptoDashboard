using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Simulation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class SimulationPeriodTests
{
    private static readonly DateOnly Latest = new(2024, 6, 30);

    [TestMethod]
    public void Start_IsNull_ForTheWholeHistory()
    {
        Assert.IsNull(SimulationPeriod.Start(Latest, null, null, null));
    }

    [TestMethod]
    public void Start_IsTheRangeBeforeTheLatestDay_WithoutAToDate()
    {
        Assert.AreEqual(new DateOnly(2024, 5, 31), SimulationPeriod.Start(Latest, null, null, 30));
    }

    [TestMethod]
    public void Start_IsTheRangeBeforeTheToDate_WhenThereIsOne()
    {
        Assert.AreEqual(new DateOnly(2024, 1, 10), SimulationPeriod.Start(Latest, null, new DateOnly(2024, 1, 20), 10));
    }

    [TestMethod]
    public void Start_UsesTheFromDate_OverTheRange()
    {
        Assert.AreEqual(new DateOnly(2023, 3, 1), SimulationPeriod.Start(Latest, new DateOnly(2023, 3, 1), null, 30));
    }

    [TestMethod]
    public void ThroughEnd_KeepsEverythingUpToTheToDate_IncludingTheToDate()
    {
        var candles = Candles.Closes(1m, 2m, 3m, 4m);

        var result = SimulationPeriod.ThroughEnd(candles, candles[2].Date);

        Assert.AreEqual(3, result.Count);
        Assert.AreEqual(candles[2].Date, result[^1].Date);
    }

    [TestMethod]
    public void ThroughEnd_KeepsTheWholeHistory_WithoutAToDate()
    {
        var candles = Candles.Closes(1m, 2m, 3m);

        Assert.AreEqual(3, SimulationPeriod.ThroughEnd(candles, null).Count);
    }

    [TestMethod]
    public void Between_AppliesBothBoundsInclusively()
    {
        var candles = Candles.Closes(1m, 2m, 3m, 4m, 5m);

        var result = SimulationPeriod.Between(candles, candles[1].Date, candles[3].Date);

        CollectionAssert.AreEqual(new[] { candles[1].Date, candles[2].Date, candles[3].Date }, result.Select(c => c.Date).ToArray());
    }

    [TestMethod]
    public void Between_WithNoBounds_KeepsEveryCandle()
    {
        var candles = Candles.Closes(1m, 2m);

        Assert.AreEqual(2, SimulationPeriod.Between(candles, null, null).Count);
    }
}
