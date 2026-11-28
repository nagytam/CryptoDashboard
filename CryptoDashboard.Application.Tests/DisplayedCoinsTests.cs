using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class DisplayedCoinsTests
{
    private static readonly CoinPrice Candle = new(new DateOnly(2024, 1, 1), 1m, 1m, 1m, 1m, 1m);

    [TestMethod]
    public void Default_KeepsOnlyBitcoinEthereumAndSolana()
    {
        var coins = new[]
        {
            new CoinHistory("XRPUSDT", "XRP", [Candle]),
            new CoinHistory("SOLUSDT", "Solana", [Candle]),
            new CoinHistory("BTCUSDT", "Bitcoin", [Candle]),
            new CoinHistory("ADAUSDT", "Cardano", [Candle]),
            new CoinHistory("ETHUSDT", "Ethereum", [Candle]),
            new CoinHistory("DOGEUSDT", "Dogecoin", [Candle]),
        };

        var shown = DisplayedCoins.Default(coins).Select(coin => coin.Symbol).ToArray();

        CollectionAssert.AreEqual(new[] { "SOLUSDT", "BTCUSDT", "ETHUSDT" }, shown);
    }

    [TestMethod]
    public void Default_SkipsADefaultCoinWithoutCandles()
    {
        var coins = new[]
        {
            new CoinHistory("BTCUSDT", "Bitcoin", [Candle]),
            new CoinHistory("ETHUSDT", "Ethereum", []),
        };

        var shown = DisplayedCoins.Default(coins).Select(coin => coin.Symbol).ToArray();

        CollectionAssert.AreEqual(new[] { "BTCUSDT" }, shown);
    }
}
