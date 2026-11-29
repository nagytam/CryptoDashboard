using CryptoDashboard.Infrastructure.Prices.Kraken;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class KrakenTickerParserTests
{
    private const string Update =
        """{"channel":"ticker","type":"update","data":[{"symbol":"BTC/USD","bid":49999.9,"bid_qty":0.5,"ask":50000.1,"ask_qty":0.2,"last":50000.0,"volume":200.5,"vwap":49500.0,"low":48000.0,"high":51000.0,"change":1000.0,"change_pct":2.04}]}""";

    [TestMethod]
    public void Parse_ReadsATickerUpdate()
    {
        var before = DateTime.UtcNow;
        var tick = KrakenTickerParser.Parse(Update);

        Assert.IsNotNull(tick);
        Assert.AreEqual("BTCUSDT", tick.Symbol);
        Assert.AreEqual(50000m, tick.Price);
        Assert.AreEqual(2.04m, tick.ChangePercent24h);
        Assert.AreEqual(51000m, tick.High24h);
        Assert.AreEqual(48000m, tick.Low24h);
        Assert.AreEqual(200.5m, tick.Volume24h);
        Assert.AreEqual(200.5m * 49500m, tick.QuoteVolume24h);
        Assert.IsTrue(tick.EventTimeUtc >= before && tick.EventTimeUtc <= DateTime.UtcNow);
        Assert.AreEqual("Kraken", tick.Source);
    }

    [TestMethod]
    public void Parse_ReturnsNullForAHeartbeat()
    {
        Assert.IsNull(KrakenTickerParser.Parse("""{"channel":"heartbeat"}"""));
    }

    [TestMethod]
    public void Parse_ReturnsNullForASubscriptionAcknowledgement()
    {
        Assert.IsNull(KrakenTickerParser.Parse("""{"method":"subscribe","success":true,"result":{"channel":"ticker","symbol":"BTC/USD"}}"""));
    }

    [TestMethod]
    public void Parse_ReturnsNullForMalformedJson()
    {
        Assert.IsNull(KrakenTickerParser.Parse("{not json"));
    }

    [TestMethod]
    public void Pair_MapsTheApplicationSymbolToTheUsdPair()
    {
        Assert.AreEqual("BTC/USD", KrakenTickerParser.Pair("BTCUSDT"));
        Assert.AreEqual("ETH/USD", KrakenTickerParser.Pair("ETHUSDT"));
    }
}
