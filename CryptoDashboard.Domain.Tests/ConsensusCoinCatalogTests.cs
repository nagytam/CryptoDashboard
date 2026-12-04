using CryptoDashboard.Domain.Cryptography;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class ConsensusCoinCatalogTests
{
    [TestMethod]
    public void Coins_HaveNameTickerAndVariant()
    {
        foreach (var coin in ConsensusCoinCatalog.All)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(coin.Name), coin.Ticker);
            Assert.IsFalse(string.IsNullOrWhiteSpace(coin.Ticker), coin.Name);
            Assert.IsFalse(string.IsNullOrWhiteSpace(coin.Variant), coin.Ticker);
        }
    }

    [TestMethod]
    public void Coins_HaveUniqueTickers()
    {
        var tickers = ConsensusCoinCatalog.All.Select(coin => coin.Ticker).ToList();

        Assert.AreEqual(tickers.Count, tickers.Distinct(StringComparer.Ordinal).Count());
    }

    [TestMethod]
    public void Running_ReturnsTheCoinsOfEachMechanismOnly()
    {
        var pow = ConsensusCoinCatalog.Running(ConsensusMechanism.ProofOfWork);
        var pos = ConsensusCoinCatalog.Running(ConsensusMechanism.ProofOfStake);

        CollectionAssert.AreEqual(new[] { "BTC", "BCH", "LTC", "DOGE", "XMR" }, pow.Select(coin => coin.Ticker).ToArray());
        CollectionAssert.AreEqual(new[] { "ETH", "ADA", "SOL", "DOT", "TRX" }, pos.Select(coin => coin.Ticker).ToArray());
        Assert.AreEqual(ConsensusCoinCatalog.All.Count, pow.Count + pos.Count);
    }

    [TestMethod]
    public void Running_ListsEveryMechanismWithAtLeastOneCoin()
    {
        foreach (var mechanism in Enum.GetValues<ConsensusMechanism>())
        {
            Assert.IsTrue(ConsensusCoinCatalog.Running(mechanism).Count > 0, mechanism.ToString());
        }
    }
}
