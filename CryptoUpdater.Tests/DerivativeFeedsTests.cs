using System.Text.Json;
using CryptoUpdater.Market;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class DerivativeFeedsTests
{
    private static readonly DateOnly Today = new(2026, 12, 5);

    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement;

    [TestMethod]
    public void TopTraderRows_WriteTheRatioOfTheDayOnly()
    {
        var json = Json("""[{"symbol":"BTCUSDT","longShortRatio":"1.5000","longAccount":"0.6","shortAccount":"0.4","timestamp":1796342400000},{"symbol":"BTCUSDT","longShortRatio":"2.0000","longAccount":"0.66","shortAccount":"0.33","timestamp":1796428800000}]""");

        var rows = DerivativeRatiosUpdater.TopTraderRows("BTCUSDT", json, Today).ToList();

        Assert.AreEqual(1, rows.Count, "the day of today is left out");
        CollectionAssert.AreEqual(new[] { "2026-12-04", "BTCUSDT", "1.5000", "" }, rows[0]);
    }

    [TestMethod]
    public void TakerRows_WriteTheBuySellRatioInItsOwnColumn()
    {
        var json = Json("""[{"buySellRatio":"0.9500","buyVol":"10","sellVol":"10.5","timestamp":1796342400000}]""");

        var rows = DerivativeRatiosUpdater.TakerRows("ETHUSDT", json, Today).ToList();

        CollectionAssert.AreEqual(new[] { "2026-12-04", "ETHUSDT", "", "0.9500" }, rows[0]);
    }

    [TestMethod]
    public void Parse_ConvertsContractsOfAUsdContractToDollarsAndSplitsLongAndShort()
    {
        var item = Json("""{"instId":"BTC-USD-SWAP","details":[{"posSide":"long","side":"sell","sz":"3","bkPx":"44000","ts":"1796462475466"},{"posSide":"short","side":"buy","sz":"2","bkPx":"45000","ts":"1796462475467"}]}""");

        var orders = LiquidationsUpdater.Parse(item, contractValue: 100m, valueCurrency: "USD").ToList();

        Assert.AreEqual(2, orders.Count);
        Assert.IsTrue(orders[0].Long);
        Assert.AreEqual(44000m, orders[0].Price);
        Assert.AreEqual(300m, orders[0].Usd, "3 contracts of 100 dollars each");
        Assert.IsFalse(orders[1].Long);
        Assert.AreEqual(200m, orders[1].Usd);
    }

    [TestMethod]
    public void Parse_MultipliesByThePriceForAContractSettledInTheCoin()
    {
        var item = Json("""{"details":[{"posSide":"long","side":"sell","sz":"4","bkPx":"2000","ts":"1796462475466"}]}""");

        var order = LiquidationsUpdater.Parse(item, contractValue: 0.1m, valueCurrency: "ETH").Single();

        Assert.AreEqual(800m, order.Usd, "4 contracts of 0.1 ETH at 2000 dollars");
    }

    [TestMethod]
    public void Hours_AddsTheOrdersOfAnHourAndBand_AndLeavesOutAPartialHour()
    {
        var first = new DateTime(2026, 12, 4, 10, 5, 0, DateTimeKind.Utc);
        var orders = new List<LiquidationsUpdater.Order>
        {
            new(first, 44_120m, true, 100m),
            new(first.AddMinutes(10), 44_180m, true, 50m),
            new(first.AddMinutes(20), 44_180m, false, 25m),
            new(first.AddHours(-1), 44_000m, true, 999m),
        };

        var hours = LiquidationsUpdater.Hours(orders, step: 100m, partialFrom: first.AddHours(-1).AddMinutes(30));

        Assert.AreEqual(1, hours.Count, "the hour that started before the partial mark is left out");
        var total = hours[(new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc), 44_100m)];
        Assert.AreEqual(150m, total.Long);
        Assert.AreEqual(25m, total.Short);
        Assert.IsTrue(hours.ContainsKey((new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc), 44_100m)));
    }
}
