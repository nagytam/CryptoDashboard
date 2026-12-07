using CryptoDashboard.Domain.Portfolio;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class IncomeTrackingTests
{
    private static readonly DateOnly Today = new(2026, 6, 1);

    private static Holding Coin(DateOnly? bought = null) =>
        new(Guid.NewGuid(), "BTCUSDT", 1m, bought, null, null);

    private static IncomeEntry Entry(Holding holding, DateOnly date, decimal amount) =>
        new(Guid.NewGuid(), holding.Id, date, amount, IncomeKind.Staking);

    private static HoldingLine Priced(Holding holding, decimal value) =>
        new(holding, HoldingStatus.Priced, null, value, null, null);

    [TestMethod]
    public void Check_AValidEntry_HasNoProblems()
    {
        var holding = Coin(Today.AddDays(-30));

        Assert.AreEqual(0, IncomeTracking.Check(Entry(holding, Today.AddDays(-1), 5m), holding, Today).Count);
    }

    [TestMethod]
    public void Check_ReportsEachBrokenRule()
    {
        var holding = Coin(Today.AddDays(-30));
        var entry = new IncomeEntry(Guid.NewGuid(), holding.Id, Today.AddDays(1), 0m, IncomeKind.Other, new string('x', HoldingRules.MaxNoteLength + 1));

        var problems = IncomeTracking.Check(entry, holding, Today);

        CollectionAssert.AreEqual(
            new[] { IncomeProblem.AmountNotPositive, IncomeProblem.DateInFuture, IncomeProblem.NoteTooLong },
            problems.ToArray());
    }

    [TestMethod]
    public void Check_AHoldingThatIsMissing_IsReported()
    {
        var problems = IncomeTracking.Check(Entry(Coin(), Today, 1m), null, Today);

        CollectionAssert.AreEqual(new[] { IncomeProblem.HoldingMissing }, problems.ToArray());
    }

    [TestMethod]
    public void Check_ADateBeforeThePurchase_IsReported()
    {
        var holding = Coin(Today.AddDays(-10));

        var problems = IncomeTracking.Check(Entry(holding, Today.AddDays(-20), 1m), holding, Today);

        CollectionAssert.AreEqual(new[] { IncomeProblem.DateBeforePurchase }, problems.ToArray());
    }

    [TestMethod]
    public void Summarise_CountsOnlyTheLastYear()
    {
        var holding = Coin();
        var entries = new[]
        {
            Entry(holding, Today.AddDays(-10), 30m),
            Entry(holding, Today.AddDays(-400), 1000m),
            Entry(holding, Today.AddDays(5), 1000m),
        };

        var summary = IncomeTracking.Summarise(entries, [Priced(holding, 1000m)], [], Today);

        Assert.AreEqual(30m, summary.Usd);
        Assert.AreEqual(3m, summary.YieldPercent);
    }

    [TestMethod]
    public void Summarise_GroupsByHoldingLargestFirst()
    {
        var btc = Coin();
        var eth = new Holding(Guid.NewGuid(), "ETHUSDT", 1m, null, null, null);
        var entries = new[]
        {
            Entry(btc, Today.AddDays(-1), 5m),
            Entry(eth, Today.AddDays(-2), 20m),
            Entry(eth, Today.AddDays(-3), 10m),
        };

        var summary = IncomeTracking.Summarise(entries, [Priced(btc, 100m), Priced(eth, 100m)], [], Today);

        Assert.AreEqual(eth.Id, summary.ByHolding[0].Holding.Id);
        Assert.AreEqual(30m, summary.ByHolding[0].Usd);
        Assert.AreEqual(2, summary.ByHolding[0].Count);
        Assert.AreEqual(5m, summary.ByHolding[1].Usd);
    }

    [TestMethod]
    public void Summarise_LeavesOutAnEntryWhoseHoldingIsGone()
    {
        var held = Coin();
        var gone = Coin();

        var summary = IncomeTracking.Summarise([Entry(gone, Today.AddDays(-1), 50m)], [Priced(held, 100m)], [], Today);

        Assert.AreEqual(0m, summary.Usd);
        Assert.AreEqual(0, summary.ByHolding.Count);
    }

    [TestMethod]
    public void Summarise_WithNoPricedValue_HasNoYield()
    {
        var summary = IncomeTracking.Summarise([], [], [], Today);

        Assert.IsNull(summary.YieldPercent);
    }
}
