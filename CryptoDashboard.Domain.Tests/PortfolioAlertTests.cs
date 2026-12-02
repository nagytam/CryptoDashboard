using CryptoDashboard.Domain.Alerts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class PortfolioAlertTests
{
    private static readonly DateTime Now = new(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void Usd_FiresAtTheLevel()
    {
        var alert = new PortfolioAlert(Guid.NewGuid(), AlertDirection.Above, 10_000m);

        Assert.IsFalse(PortfolioAlerts.IsMet(alert, 9_999.99m));
        Assert.IsTrue(PortfolioAlerts.IsMet(alert, 10_000m));
    }

    [TestMethod]
    public void Percent_IsMeasuredFromTheReferenceValue()
    {
        var rise = new PortfolioAlert(Guid.NewGuid(), AlertDirection.Above, 10m, AlertUnit.Percent, ReferenceValue: 5_000m);
        var fall = new PortfolioAlert(Guid.NewGuid(), AlertDirection.Below, 10m, AlertUnit.Percent, ReferenceValue: 5_000m);

        Assert.AreEqual(5_500m, PortfolioAlerts.Level(rise));
        Assert.AreEqual(4_500m, PortfolioAlerts.Level(fall));
        Assert.IsTrue(PortfolioAlerts.IsMet(fall, 4_500m));
    }

    [TestMethod]
    public void Percent_NeedsAReferenceValue()
    {
        Assert.IsFalse(PortfolioAlerts.IsValid(new PortfolioAlert(Guid.NewGuid(), AlertDirection.Above, 10m, AlertUnit.Percent)));
    }

    [TestMethod]
    public void Check_FiresOnce_AndKeepsTheFirstFiring()
    {
        var alert = new PortfolioAlert(Guid.NewGuid(), AlertDirection.Above, 10_000m);

        var first = PortfolioAlerts.Check([alert], 10_500m, Now);
        Assert.AreEqual(1, first.Fired.Count);
        Assert.AreEqual(10_500m, first.Alerts[0].TriggeredValue);

        var second = PortfolioAlerts.Check(first.Alerts, 12_000m, Now.AddSeconds(1));
        Assert.AreEqual(0, second.Fired.Count);
        Assert.AreEqual(10_500m, second.Alerts[0].TriggeredValue);
    }
}
