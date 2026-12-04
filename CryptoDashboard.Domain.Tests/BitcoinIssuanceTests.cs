using CryptoDashboard.Domain.Mining;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class BitcoinIssuanceTests
{
    [TestMethod]
    public void Subsidy_HalvesEveryEraAndRoundsDownLikeTheProtocol()
    {
        Assert.AreEqual(5_000_000_000L, BitcoinIssuance.Subsidy(0));
        Assert.AreEqual(5_000_000_000L, BitcoinIssuance.Subsidy(209_999));
        Assert.AreEqual(2_500_000_000L, BitcoinIssuance.Subsidy(210_000));
        Assert.AreEqual(312_500_000L, BitcoinIssuance.Subsidy(840_000));
        Assert.AreEqual(156_250_000L, BitcoinIssuance.Subsidy(1_050_000));
    }

    [TestMethod]
    public void Subsidy_IsZeroFromTheSixtyFourthHalvingOn()
    {
        Assert.AreEqual(0L, BitcoinIssuance.Subsidy(BitcoinIssuance.HeightOfHalving(BitcoinIssuance.MaxHalvings)));
        Assert.AreEqual(0L, BitcoinIssuance.Subsidy(long.MaxValue));
    }

    [TestMethod]
    public void TotalSupply_IsTheProtocolLimitWithTheRoundingOfTheSubsidy()
    {
        // The well-known total is 20,999,999.9769 BTC: just under 21 million because of the rounding.
        Assert.AreEqual(2_099_999_997_690_000L, BitcoinIssuance.TotalSupply);
    }

    [TestMethod]
    public void IssuedAfter_CountsTheBlocksOfEachEra()
    {
        Assert.AreEqual(0L, BitcoinIssuance.IssuedAfter(0));
        Assert.AreEqual(5_000_000_000L, BitcoinIssuance.IssuedAfter(1));
        Assert.AreEqual(210_000L * 5_000_000_000L, BitcoinIssuance.IssuedAfter(210_000));
        Assert.AreEqual(210_000L * 5_000_000_000L + 10L * 2_500_000_000L, BitcoinIssuance.IssuedAfter(210_010));
    }

    [TestMethod]
    public void EstimatedHeight_AdvancesOneDayPer144Blocks()
    {
        Assert.AreEqual(840_000L, BitcoinIssuance.EstimatedHeight(new DateOnly(2024, 4, 20)));
        Assert.AreEqual(840_000L + 144L, BitcoinIssuance.EstimatedHeight(new DateOnly(2024, 4, 21)));
    }

    [TestMethod]
    public void EstimatedDate_IsTheInverseOfEstimatedHeightOnWholeDays()
    {
        var date = new DateOnly(2027, 6, 1);
        Assert.AreEqual(date, BitcoinIssuance.EstimatedDate(BitcoinIssuance.EstimatedHeight(date)));
    }

    [TestMethod]
    public void HalvingAt_GivesTheHeightSubsidyAndIssuedSupply()
    {
        var fifth = BitcoinIssuance.HalvingAt(5);

        Assert.AreEqual(1_050_000L, fifth.Height);
        Assert.AreEqual(156_250_000L, fifth.SubsidyAfter);
        Assert.AreEqual(BitcoinIssuance.IssuedAfter(1_050_000), fifth.IssuedAtHalving);
        Assert.AreEqual(new DateOnly(2024, 4, 20).AddDays((1_050_000 - 840_000) / 144), fifth.EstimatedDate);
    }

    [TestMethod]
    public void SnapshotOn_NamesTheNextHalvingAndTheBlocksLeftToIt()
    {
        var date = new DateOnly(2026, 12, 4);
        var snapshot = BitcoinIssuance.SnapshotOn(date);

        Assert.AreEqual(BitcoinIssuance.EstimatedHeight(date), snapshot.EstimatedHeight);
        Assert.AreEqual(312_500_000L, snapshot.Subsidy);
        Assert.AreEqual(1_050_000L, snapshot.NextHalving.Height);
        Assert.AreEqual(1_050_000L - snapshot.EstimatedHeight, snapshot.BlocksToNextHalving);
        Assert.AreEqual(BitcoinIssuance.TotalSupply - snapshot.IssuedSupply, snapshot.RemainingSupply);
        Assert.AreEqual(312_500_000L * 144 * 365, snapshot.AnnualIssuance);
    }

    [TestMethod]
    public void Upcoming_ListsTheHalvingsAfterTheDayInOrder()
    {
        var upcoming = BitcoinIssuance.Upcoming(new DateOnly(2026, 12, 4), 3);

        CollectionAssert.AreEqual(new[] { 5, 6, 7 }, upcoming.Select(halving => halving.Number).ToArray());
        Assert.IsTrue(upcoming.All(halving => halving.Height > BitcoinIssuance.EstimatedHeight(new DateOnly(2026, 12, 4))));
    }

    [TestMethod]
    public void Upcoming_StopsWhenTheSubsidyIsZero()
    {
        // The sixty-fourth halving is around the year 2280 at the target interval.
        var upcoming = BitcoinIssuance.Upcoming(new DateOnly(2300, 1, 1), 10);

        Assert.AreEqual(0, upcoming.Count);
    }
}
