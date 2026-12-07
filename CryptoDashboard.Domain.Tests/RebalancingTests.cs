using CryptoDashboard.Domain.Portfolio;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class RebalancingTests
{
    private static Holding Coin(string symbol = "BTCUSDT") =>
        new(Guid.NewGuid(), symbol, 1m, null, null, null);

    private static HoldingLine Priced(Holding holding, decimal value, decimal price = 1m) =>
        new(holding, HoldingStatus.Priced, new HoldingPrice(price, null), value, null, null);

    [TestMethod]
    public void Plan_MovesTheTargetedHoldingsToTheirShares()
    {
        var a = Coin("BTCUSDT");
        var b = Coin("ETHUSDT");
        var lines = new[] { Priced(a, 300m, price: 10m), Priced(b, 100m) };
        var targets = new[] { new PortfolioTarget(a.Id, 50m), new PortfolioTarget(b.Id, 50m) };

        var plan = Rebalancing.Plan(lines, targets);

        Assert.IsTrue(plan.IsBalanced);
        Assert.AreEqual(400m, plan.TargetedValue);
        var sellA = plan.Lines.Single(line => line.Holding.Id == a.Id);
        Assert.AreEqual(-100m, sellA.TradeValue);
        Assert.AreEqual(-10m, sellA.TradeUnits, "The trade in units is the trade in dollars over the price");
        Assert.AreEqual(75m, sellA.CurrentPercent);
        var buyB = plan.Lines.Single(line => line.Holding.Id == b.Id);
        Assert.AreEqual(100m, buyB.TradeValue);
        Assert.AreEqual(100m, buyB.TradeUnits);
    }

    [TestMethod]
    public void Plan_LeavesOutAHoldingWithoutATarget()
    {
        var targeted = Coin();
        var untargeted = Coin("ETHUSDT");
        var lines = new[] { Priced(targeted, 100m), Priced(untargeted, 900m) };

        var plan = Rebalancing.Plan(lines, [new PortfolioTarget(targeted.Id, 100m)]);

        Assert.AreEqual(1, plan.Lines.Count);
        Assert.AreEqual(100m, plan.TargetedValue);
        Assert.IsTrue(plan.IsBalanced);
        Assert.AreEqual(0m, plan.Lines[0].TradeValue);
    }

    [TestMethod]
    public void Plan_IsNotBalancedUnlessTheTargetsAddUpToOneHundred()
    {
        var a = Coin();
        var plan = Rebalancing.Plan([Priced(a, 100m)], [new PortfolioTarget(a.Id, 60m)]);

        Assert.IsFalse(plan.IsBalanced);
        Assert.AreEqual(60m, plan.TargetTotalPercent);
    }

    [TestMethod]
    public void Plan_WithNoTargets_HasNoLines()
    {
        var plan = Rebalancing.Plan([Priced(Coin(), 100m)], []);

        Assert.AreEqual(0, plan.Lines.Count);
        Assert.IsFalse(plan.IsBalanced);
    }

    [TestMethod]
    public void Plan_LeavesOutAHoldingWithoutAPrice()
    {
        var a = Coin();
        var unpriced = new HoldingLine(Coin("ETHUSDT"), HoldingStatus.NoPrice, null, null, null, null);

        var plan = Rebalancing.Plan([Priced(a, 100m), unpriced], [new PortfolioTarget(a.Id, 100m), new PortfolioTarget(unpriced.Holding.Id, 0m)]);

        Assert.AreEqual(1, plan.Lines.Count);
        Assert.AreEqual(100m, plan.TargetTotalPercent);
    }
}
