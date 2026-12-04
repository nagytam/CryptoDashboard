using CryptoDashboard.Domain.Cryptography;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class CryptoCoinTests
{
    [TestMethod]
    public void Coins_UseOnlyAlgorithmsOfTheCatalog()
    {
        foreach (var coin in CryptoCoinCatalog.All)
        {
            foreach (var use in coin.Uses)
            {
                Assert.IsNotNull(CryptoAlgorithmCatalog.Find(use.AlgorithmSlug), $"{coin.Ticker}: {use.AlgorithmSlug}");
            }
        }
    }

    [TestMethod]
    public void Coins_HaveNameTickerAndAtLeastOneUse()
    {
        foreach (var coin in CryptoCoinCatalog.All)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(coin.Name), coin.Ticker);
            Assert.IsFalse(string.IsNullOrWhiteSpace(coin.Ticker), coin.Name);
            Assert.IsTrue(coin.Uses.Count > 0, coin.Ticker);
        }
    }

    [TestMethod]
    public void Coins_HaveUniqueTickers()
    {
        var tickers = CryptoCoinCatalog.All.Select(coin => coin.Ticker).ToList();

        Assert.AreEqual(tickers.Count, tickers.Distinct(StringComparer.Ordinal).Count());
    }

    [TestMethod]
    public void Coins_ListEachAlgorithmOnlyOnce()
    {
        foreach (var coin in CryptoCoinCatalog.All)
        {
            var slugs = coin.Uses.Select(use => use.AlgorithmSlug).ToList();

            Assert.AreEqual(slugs.Count, slugs.Distinct(StringComparer.Ordinal).Count(), coin.Ticker);
        }
    }

    [TestMethod]
    public void UsersOf_ReturnsTheCoinsThatRelyOnTheAlgorithm()
    {
        var users = CryptoCoinCatalog.UsersOf("ed25519");

        CollectionAssert.AreEqual(
            new[] { "XRP", "SOL", "ADA", "XMR" },
            users.Select(user => user.Coin.Ticker).ToArray());
        Assert.IsTrue(users.All(user => user.Role == CryptoCoinRole.Signatures));
    }

    [TestMethod]
    public void UsersOf_IsEmptyForAnAlgorithmNoCoinUses()
    {
        Assert.AreEqual(0, CryptoCoinCatalog.UsersOf("md5").Count);
    }
}
