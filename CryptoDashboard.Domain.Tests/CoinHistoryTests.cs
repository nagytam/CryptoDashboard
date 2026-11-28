using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class CoinHistoryTests
{
    [TestMethod]
    public void CoinSymbol_DropsTheQuoteCurrency()
    {
        Assert.AreEqual("BTC", new CoinHistory("BTCUSDT", "Bitcoin", []).CoinSymbol);
    }

    [TestMethod]
    public void Latest_IsTheLastCandle_OrNullWhenThereAreNone()
    {
        var coin = new CoinHistory("BTCUSDT", "Bitcoin", Candles.Closes(1m, 2m));

        Assert.AreEqual(2m, coin.Latest!.Close);
        Assert.IsNull(new CoinHistory("BTCUSDT", "Bitcoin", []).Latest);
    }

    [TestMethod]
    public void ChangePercent_MeasuresTheLatestCloseAgainstTheDaysBefore()
    {
        var coin = new CoinHistory("ETHUSDT", "Ethereum", Candles.Closes(100m, 110m, 121m));

        Assert.AreEqual(10m, coin.ChangePercent(1));
        Assert.AreEqual(21m, coin.ChangePercent(2));
    }

    [TestMethod]
    public void ChangePercent_IsNullWhenThereIsNotEnoughHistory()
    {
        var coin = new CoinHistory("ETHUSDT", "Ethereum", Candles.Closes(100m, 110m, 121m));

        Assert.IsNull(coin.ChangePercent(3));
    }

    [TestMethod]
    public void ChangePercent_IsNullWhenThePreviousCloseIsZero()
    {
        var coin = new CoinHistory("ETHUSDT", "Ethereum", Candles.Closes(0m, 5m));

        Assert.IsNull(coin.ChangePercent(1));
    }
}
