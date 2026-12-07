using CryptoDashboard.Domain.Portfolio;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class MoneyWeightedReturnTests
{
    private static readonly DateOnly Bought = new(2024, 1, 1);
    private static readonly DateOnly Today = new(2026, 1, 1);

    [TestMethod]
    public void Annualised_DoublingInAYear_IsOneHundredPercent()
    {
        var flows = new[] { new CashFlow(Bought, -100m), new CashFlow(Bought.AddDays(365), 200m) };

        AssertNear(100m, MoneyWeightedReturn.Annualised(flows), 0.001m);
    }

    [TestMethod]
    public void Annualised_TenPercentAYearOverTwoYears_IsTenPercent()
    {
        var flows = new[] { new CashFlow(Bought, -100m), new CashFlow(Bought.AddDays(730), 121m) };

        AssertNear(10m, MoneyWeightedReturn.Annualised(flows), 0.001m);
    }

    [TestMethod]
    public void Annualised_WithOnlyMoneyIn_IsNull()
    {
        var flows = new[] { new CashFlow(Bought, -100m), new CashFlow(Today, -50m) };

        Assert.IsNull(MoneyWeightedReturn.Annualised(flows));
    }

    [TestMethod]
    public void Annualised_WithOneFlow_IsNull()
    {
        Assert.IsNull(MoneyWeightedReturn.Annualised([new CashFlow(Bought, -100m)]));
    }

    [TestMethod]
    public void For_AHoldingWorthMoreThanItCost_GivesItsAnnualisedGain()
    {
        // Bought for 100 two years ago, worth 121 now: a 10% gain a year, compounded.
        var bought = Today.AddDays(-730);
        var line = Line(Held(bought, costPrice: 10m), value: 121m, cost: 100m);

        var result = MoneyWeightedReturn.For([line], [], [], Today);

        Assert.AreEqual(1, result.CoveredCount);
        Assert.AreEqual(bought, result.From);
        AssertNear(10m, result.AnnualisedPercent, 0.001m);
    }

    [TestMethod]
    public void For_CountsIncomeAsMoneyBackOnItsDay()
    {
        var holding = Held(Bought, costPrice: 10m);
        var lines = new[] { Line(holding, value: 100m, cost: 100m) };
        var withoutIncome = MoneyWeightedReturn.For(lines, [], [], Today);

        var income = new[] { new IncomeEntry(Guid.NewGuid(), holding.Id, Bought.AddDays(365), 20m, IncomeKind.Dividend) };
        var withIncome = MoneyWeightedReturn.For(lines, income, [], Today);

        Assert.IsNotNull(withoutIncome.AnnualisedPercent);
        Assert.IsNotNull(withIncome.AnnualisedPercent);
        Assert.IsTrue(withIncome.AnnualisedPercent > withoutIncome.AnnualisedPercent, "Income paid back should raise the return");
    }

    [TestMethod]
    public void For_LeavesOutAHoldingWithoutACostPrice()
    {
        var covered = Line(Held(Bought, costPrice: 10m), value: 150m, cost: 100m);
        var uncovered = Line(Held(Bought, costPrice: null), value: 50m, cost: null);

        var result = MoneyWeightedReturn.For([covered, uncovered], [], [], Today);

        Assert.AreEqual(1, result.CoveredCount);
        Assert.AreEqual(2, result.Count);
    }

    [TestMethod]
    public void For_NoCoveredHolding_HasNoReturn()
    {
        var result = MoneyWeightedReturn.For([Line(Held(null, costPrice: null), value: 50m, cost: null)], [], [], Today);

        Assert.IsNull(result.AnnualisedPercent);
        Assert.AreEqual(0, result.CoveredCount);
    }

    private static Holding Held(DateOnly? bought, decimal? costPrice) =>
        new(Guid.NewGuid(), "BTCUSDT", 10m, bought, costPrice, null);

    private static HoldingLine Line(Holding holding, decimal value, decimal? cost) =>
        new(holding, HoldingStatus.Priced, null, value, cost, cost is { } c ? value - c : null);

    private static void AssertNear(decimal expected, decimal? actual, decimal tolerance)
    {
        Assert.IsNotNull(actual, "The return should have a value");
        Assert.IsTrue(Math.Abs(expected - actual.Value) <= tolerance, $"Expected {expected} but was {actual}");
    }
}
