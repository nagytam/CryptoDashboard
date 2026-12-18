using CryptoDashboard.Domain.Quantum;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class QuantumReadinessTests
{
    private static readonly DateOnly Day = new(2026, 12, 18);

    private static CoinQuantumReadiness Coin(string name, QuantumStage stage, decimal? cap, int? rank) => new(
        Day, Day, name + "USDT", name, stage, "ECDSA", [], [], "None published.", [], cap, rank);

    [TestMethod]
    public void HasPlan_IsTrueFromAProposalOn()
    {
        Assert.IsFalse(Coin("A", QuantumStage.NoPublicPlan, null, null).HasPlan);
        Assert.IsFalse(Coin("A", QuantumStage.Discussed, null, null).HasPlan);
        Assert.IsFalse(Coin("A", QuantumStage.Research, null, null).HasPlan);
        Assert.IsTrue(Coin("A", QuantumStage.Proposed, null, null).HasPlan);
        Assert.IsTrue(Coin("A", QuantumStage.Testnet, null, null).HasPlan);
        Assert.IsTrue(Coin("A", QuantumStage.Live, null, null).HasPlan);
    }

    [TestMethod]
    public void Ranked_OrdersByRankAndPutsCoinsWithoutARankLast()
    {
        var ranked = QuantumReadinessMetrics.Ranked(
        [
            Coin("Unranked", QuantumStage.Research, null, null),
            Coin("Second", QuantumStage.Research, 2, 2),
            Coin("First", QuantumStage.Research, 1, 1),
        ]);

        CollectionAssert.AreEqual(new[] { "First", "Second", "Unranked" }, ranked.Select(coin => coin.Name).ToArray());
    }

    [TestMethod]
    public void ShareOfMarketWithPlan_IsTheValueOfTheCoinsWithAPlanOverAllValued()
    {
        var share = QuantumReadinessMetrics.ShareOfMarketWithPlan(
        [
            Coin("Planned", QuantumStage.Proposed, 300m, 1),
            Coin("Unplanned", QuantumStage.NoPublicPlan, 100m, 2),
            Coin("NoFigure", QuantumStage.Proposed, null, null),
        ]);

        Assert.AreEqual(75m, share);
    }

    [TestMethod]
    public void ShareOfMarketWithPlan_IsNullWithoutFigures()
    {
        Assert.IsNull(QuantumReadinessMetrics.ShareOfMarketWithPlan([Coin("A", QuantumStage.Proposed, null, null)]));
    }
}
