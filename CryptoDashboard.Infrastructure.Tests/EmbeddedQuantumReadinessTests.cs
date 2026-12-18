using CryptoDashboard.Domain.Quantum;
using CryptoDashboard.Infrastructure.Quantum;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class EmbeddedQuantumReadinessTests
{
    [TestMethod]
    public void Coins_HaveOneRowEachWithAnAssessmentAndADate()
    {
        var coins = new EmbeddedQuantumReadiness().Coins;

        Assert.AreEqual(10, coins.Count);
        Assert.AreEqual(coins.Count, coins.Select(coin => coin.Symbol).Distinct().Count());
        Assert.IsTrue(coins.All(coin => coin.Name.Length > 0 && coin.Timeline.Length > 0 && coin.Problems.Count > 0 && coin.ReviewedOn <= coin.Date));
    }

    [TestMethod]
    public void Coins_ReadTheStageAndTheListsOfBitcoin()
    {
        var bitcoin = new EmbeddedQuantumReadiness().Coins.Single(coin => coin.Symbol == "BTCUSDT");

        Assert.AreEqual(QuantumStage.Proposed, bitcoin.Stage);
        Assert.IsTrue(bitcoin.Solutions.Any(solution => solution.StartsWith("BIP-360", StringComparison.Ordinal)));
        Assert.IsTrue(bitcoin.Sources.All(source => source.StartsWith("https://", StringComparison.Ordinal)));
    }
}
