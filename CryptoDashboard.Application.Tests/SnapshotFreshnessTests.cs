using CryptoDashboard.Application.Formatting;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class SnapshotFreshnessTests
{
    private static readonly DateOnly Today = new(2026, 12, 17);

    [TestMethod]
    public void IsSnapshotOld_SameDay_IsNotOld()
    {
        Assert.IsFalse(DataFreshness.IsSnapshotOld(Today, Today));
    }

    [TestMethod]
    public void IsSnapshotOld_ExactlyTheLimit_IsNotOld()
    {
        var asOf = Today.AddDays(-DataFreshness.MaxSnapshotAgeDays);

        Assert.IsFalse(DataFreshness.IsSnapshotOld(asOf, Today));
    }

    [TestMethod]
    public void IsSnapshotOld_OneDayPastTheLimit_IsOld()
    {
        var asOf = Today.AddDays(-DataFreshness.MaxSnapshotAgeDays - 1);

        Assert.IsTrue(DataFreshness.IsSnapshotOld(asOf, Today));
    }

    [TestMethod]
    public void IsSnapshotOld_StockExchangeSnapshotFromMay_IsOldInDecember()
    {
        Assert.IsTrue(DataFreshness.IsSnapshotOld(new DateOnly(2026, 5, 31), Today));
    }
}
