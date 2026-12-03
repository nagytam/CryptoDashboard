using CryptoDashboard.Application.Economy;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class GrowthStatisticsTests
{
    [TestMethod]
    public void YearOverYearChange_IsTheDifferenceToTheSameMonthOfTheYearBefore()
    {
        var points = new List<(DateOnly Date, decimal Value)>
        {
            (new DateOnly(2020, 1, 1), 1.5m),
            (new DateOnly(2020, 2, 1), 1.7m),
            (new DateOnly(2021, 1, 1), 3.5m),
        };

        var changes = GrowthStatistics.YearOverYearChange(points);

        Assert.AreEqual(1, changes.Count);
        Assert.AreEqual(new DateOnly(2021, 1, 1), changes[0].Date);
        Assert.AreEqual(2.0m, changes[0].Value);
    }

    [TestMethod]
    public void YearOverYearChange_KeepsANegativeChangeAndAZeroEarlierValue()
    {
        var points = new List<(DateOnly Date, decimal Value)>
        {
            (new DateOnly(2020, 6, 1), 0m),
            (new DateOnly(2021, 6, 1), -0.5m),
        };

        var changes = GrowthStatistics.YearOverYearChange(points);

        Assert.AreEqual(-0.5m, changes.Single().Value);
    }
}
