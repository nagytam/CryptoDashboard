using CryptoDashboard.Infrastructure.Prices.Binance;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class BinanceTickerParserTests
{
    // A real message from wss://stream.binance.com:9443/ws/btcusdt@ticker, captured on 2026-11-29.
    private const string RawTicker =
        """{"e":"24hrTicker","E":1795940785015,"s":"BTCUSDT","p":"-926.61000000","P":"-1.553","w":"59315.99325189","x":"59666.46000000","c":"58739.85000000","Q":"0.05400000","b":"58739.84000000","B":"1.08029000","a":"58739.85000000","A":"0.04949000","o":"59666.46000000","h":"59719.69000000","l":"58440.28000000","v":"9442.74561000","q":"560105834.88204560","O":1795854385004,"C":1795940785004,"F":6923792527,"L":6925812315,"n":2019789}""";

    [TestMethod]
    public void Parse_ReadsARawTickerMessage()
    {
        var tick = BinanceTickerParser.Parse(RawTicker);

        Assert.IsNotNull(tick);
        Assert.AreEqual("BTCUSDT", tick.Symbol);
        Assert.AreEqual(58739.85m, tick.Price);
        Assert.AreEqual(-1.553m, tick.ChangePercent24h);
        Assert.AreEqual(59719.69m, tick.High24h);
        Assert.AreEqual(58440.28m, tick.Low24h);
        Assert.AreEqual(9442.74561m, tick.Volume24h);
        Assert.AreEqual(560105834.88204560m, tick.QuoteVolume24h);
        Assert.AreEqual(DateTimeOffset.FromUnixTimeMilliseconds(1795940785015).UtcDateTime, tick.EventTimeUtc);
        Assert.AreEqual("Binance", tick.Source);
    }

    [TestMethod]
    public void Parse_ReadsTheDataOfACombinedStreamMessage()
    {
        var tick = BinanceTickerParser.Parse("{\"stream\":\"btcusdt@ticker\",\"data\":" + RawTicker + "}");

        Assert.IsNotNull(tick);
        Assert.AreEqual("BTCUSDT", tick.Symbol);
        Assert.AreEqual(58739.85m, tick.Price);
    }

    [TestMethod]
    public void Parse_ReturnsNullForASubscriptionAcknowledgement()
    {
        Assert.IsNull(BinanceTickerParser.Parse("{\"result\":null,\"id\":1}"));
    }

    [TestMethod]
    public void Parse_ReturnsNullForAnotherEventType()
    {
        Assert.IsNull(BinanceTickerParser.Parse("{\"e\":\"trade\",\"s\":\"BTCUSDT\"}"));
    }

    [TestMethod]
    public void Parse_ReturnsNullForMalformedJson()
    {
        Assert.IsNull(BinanceTickerParser.Parse("{not json"));
    }
}
