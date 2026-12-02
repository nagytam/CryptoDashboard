using CryptoDashboard.Domain.Alerts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class PriceAlertTests
{
    private static readonly DateTime Now = new(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void Above_FiresAtOrAboveTheLevel()
    {
        var alert = new PriceAlert(Guid.NewGuid(), "BTCUSDT", AlertDirection.Above, 100m);

        Assert.IsFalse(PriceAlerts.IsMet(alert, 99.99m));
        Assert.IsTrue(PriceAlerts.IsMet(alert, 100m));
    }

    [TestMethod]
    public void Below_FiresAtOrBelowTheLevel()
    {
        var alert = new PriceAlert(Guid.NewGuid(), "BTCUSDT", AlertDirection.Below, 100m);

        Assert.IsFalse(PriceAlerts.IsMet(alert, 100.01m));
        Assert.IsTrue(PriceAlerts.IsMet(alert, 100m));
    }

    [TestMethod]
    public void Check_FiresOnce_AndStaysFiredUntilChangedBack()
    {
        var alert = new PriceAlert(Guid.NewGuid(), "BTCUSDT", AlertDirection.Above, 100m);

        var first = PriceAlerts.Check([alert], "BTCUSDT", 101m, Now);
        Assert.AreEqual(1, first.Fired.Count);
        Assert.AreEqual(Now, first.Alerts[0].TriggeredAtUtc);
        Assert.AreEqual(101m, first.Alerts[0].TriggeredPrice);

        var second = PriceAlerts.Check(first.Alerts, "BTCUSDT", 105m, Now.AddSeconds(1));
        Assert.AreEqual(0, second.Fired.Count, "a fired alert does not fire again");
        Assert.AreEqual(Now, second.Alerts[0].TriggeredAtUtc, "the first firing is kept");
    }

    [TestMethod]
    public void Check_IgnoresOtherSymbolsAndUnmetLevels()
    {
        var eth = new PriceAlert(Guid.NewGuid(), "ETHUSDT", AlertDirection.Below, 2000m);

        var check = PriceAlerts.Check([eth], "BTCUSDT", 1m, Now);

        Assert.AreEqual(0, check.Fired.Count);
        Assert.IsNull(check.Alerts[0].TriggeredAtUtc);
    }

    [TestMethod]
    public void IsValid_NeedsASymbolAndAPositiveLevel()
    {
        Assert.IsTrue(PriceAlerts.IsValid(new PriceAlert(Guid.NewGuid(), "BTCUSDT", AlertDirection.Above, 0.01m)));
        Assert.IsFalse(PriceAlerts.IsValid(new PriceAlert(Guid.NewGuid(), "", AlertDirection.Above, 1m)));
        Assert.IsFalse(PriceAlerts.IsValid(new PriceAlert(Guid.NewGuid(), "BTCUSDT", AlertDirection.Above, 0m)));
    }

    [TestMethod]
    public void Percent_AboveFiresAtTheReferenceRaisedByThePercentage()
    {
        var alert = new PriceAlert(Guid.NewGuid(), "BTCUSDT", AlertDirection.Above, 5m, Unit: AlertUnit.Percent, ReferencePrice: 200m);

        Assert.AreEqual(210m, PriceAlerts.Level(alert));
        Assert.IsFalse(PriceAlerts.IsMet(alert, 209.99m));
        Assert.IsTrue(PriceAlerts.IsMet(alert, 210m));
    }

    [TestMethod]
    public void Percent_BelowFiresAtTheReferenceLoweredByThePercentage()
    {
        var alert = new PriceAlert(Guid.NewGuid(), "BTCUSDT", AlertDirection.Below, 10m, Unit: AlertUnit.Percent, ReferencePrice: 200m);

        Assert.AreEqual(180m, PriceAlerts.Level(alert));
        Assert.IsFalse(PriceAlerts.IsMet(alert, 180.01m));
        Assert.IsTrue(PriceAlerts.IsMet(alert, 180m));
    }

    [TestMethod]
    public void Percent_NeedsAReferencePriceAndAFallOfLessThan100()
    {
        Assert.IsFalse(PriceAlerts.IsValid(new PriceAlert(Guid.NewGuid(), "BTCUSDT", AlertDirection.Above, 5m, Unit: AlertUnit.Percent)));
        Assert.IsFalse(PriceAlerts.IsValid(new PriceAlert(Guid.NewGuid(), "BTCUSDT", AlertDirection.Below, 100m, Unit: AlertUnit.Percent, ReferencePrice: 200m)));
        Assert.IsTrue(PriceAlerts.IsValid(new PriceAlert(Guid.NewGuid(), "BTCUSDT", AlertDirection.Above, 250m, Unit: AlertUnit.Percent, ReferencePrice: 200m)));
        Assert.IsNull(PriceAlerts.Level(new PriceAlert(Guid.NewGuid(), "BTCUSDT", AlertDirection.Above, 5m, Unit: AlertUnit.Percent)));
    }
}
