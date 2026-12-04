using CryptoDashboard.Application.Staking;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class StakingYieldsTests
{
    [TestMethod]
    public void IsOutdated_ComparesTheAgeWithTheLimit()
    {
        var yield = new StakingYield("Test", "TST", 3m, new DateOnly(2026, 10, 1), "source", "note");

        Assert.IsFalse(StakingYields.IsOutdated(yield, new DateOnly(2026, 10, 1).AddDays(StakingYields.MaxAgeDays)));
        Assert.IsTrue(StakingYields.IsOutdated(yield, new DateOnly(2026, 10, 1).AddDays(StakingYields.MaxAgeDays + 1)));
    }

    [TestMethod]
    public void DifferenceToTreasury_IsInPercentagePoints()
    {
        var yield = new StakingYield("Test", "TST", 5.5m, new DateOnly(2026, 10, 1), "source", "note");

        Assert.AreEqual(1.5m, StakingYields.DifferenceToTreasury(yield, 4m));
    }

    [TestMethod]
    public void All_HaveAPositiveYieldAndASourceAndADate()
    {
        foreach (var yield in StakingYields.All)
        {
            Assert.IsTrue(yield.YieldPercent > 0, yield.Ticker);
            Assert.IsFalse(string.IsNullOrWhiteSpace(yield.Source), yield.Ticker);
            Assert.AreNotEqual(default, yield.AsOf, yield.Ticker);
        }
    }
}
