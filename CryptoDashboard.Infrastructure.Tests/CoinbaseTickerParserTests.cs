using CryptoDashboard.Infrastructure.Prices.Coinbase;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class CoinbaseTickerParserTests
{
    private const string Ticker =
        """{"type":"ticker","sequence":1,"product_id":"BTC-USD","price":"50000.00","open_24h":"49000.00","volume_24h":"100.5","low_24h":"48000.00","high_24h":"51000.00","best_bid":"49999","best_ask":"50001","side":"buy","time":"2026-11-29T08:00:00.123456Z","trade_id":1,"last_size":"0.1"}""";

    [TestMethod]
    public void Parse_ReadsATickerMessage()
    {
        var tick = CoinbaseTickerParser.Parse(Ticker);

        Assert.IsNotNull(tick);
        Assert.AreEqual("BTCUSDT", tick.Symbol);
        Assert.AreEqual(50000m, tick.Price);
        Assert.AreEqual(2.04m, Math.Round(tick.ChangePercent24h, 2));
        Assert.AreEqual(51000m, tick.High24h);
        Assert.AreEqual(48000m, tick.Low24h);
        Assert.AreEqual(100.5m, tick.Volume24h);
        Assert.AreEqual(5025000m, tick.QuoteVolume24h);
        Assert.AreEqual(new DateTime(2026, 11, 29, 8, 0, 0, 123, DateTimeKind.Utc).AddTicks(4560), tick.EventTimeUtc);
        Assert.AreEqual("Coinbase", tick.Source);
    }

    [TestMethod]
    public void Parse_ReturnsNullForASubscriptionsMessage()
    {
        Assert.IsNull(CoinbaseTickerParser.Parse("""{"type":"subscriptions","channels":[{"name":"ticker","product_ids":["BTC-USD"]}]}"""));
    }

    [TestMethod]
    public void Parse_ReturnsNullForAnError()
    {
        Assert.IsNull(CoinbaseTickerParser.Parse("""{"type":"error","message":"Failed to subscribe"}"""));
    }

    [TestMethod]
    public void Parse_ReturnsNullForMalformedJson()
    {
        Assert.IsNull(CoinbaseTickerParser.Parse("{not json"));
    }

    [TestMethod]
    public void ProductId_MapsTheApplicationSymbolToTheUsdPair()
    {
        Assert.AreEqual("BTC-USD", CoinbaseTickerParser.ProductId("BTCUSDT"));
        Assert.AreEqual("SOL-USD", CoinbaseTickerParser.ProductId("solusdt"));
    }
}
