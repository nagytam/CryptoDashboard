using CryptoDashboard.Domain.Simulation;
using CryptoDashboard.Infrastructure.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class OptimalDefaultsCoverageTests
{
    // The stored defaults are keyed by trading pair. If a coin is added or renamed without its defaults, the
    // simulator silently keeps the generic values, so the two lists must match.
    [TestMethod]
    public void EveryEmbeddedCoin_HasStoredDefaults()
    {
        var coins = new EmbeddedPriceHistory(typeof(EmbeddedPriceHistory).Assembly).Coins;

        Assert.IsNotEmpty(coins);
        foreach (var coin in coins)
        {
            Assert.IsNotNull(OptimalDefaults.For(coin.Symbol), $"{coin.Symbol} has no stored optimal defaults.");
        }
    }

    [TestMethod]
    public void EveryStoredDefault_BelongsToAnEmbeddedCoin()
    {
        var symbols = new EmbeddedPriceHistory(typeof(EmbeddedPriceHistory).Assembly).Coins
            .Select(coin => coin.Symbol)
            .ToHashSet();

        foreach (var symbol in OptimalDefaults.Symbols)
        {
            Assert.IsTrue(symbols.Contains(symbol), $"{symbol} has stored defaults but no embedded price history.");
        }
    }
}
