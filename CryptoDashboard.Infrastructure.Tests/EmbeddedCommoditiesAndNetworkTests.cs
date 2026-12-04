using CryptoDashboard.Domain.Commodities;
using CryptoDashboard.Infrastructure.BitcoinNetwork;
using CryptoDashboard.Infrastructure.Commodities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class EmbeddedCommoditiesAndNetworkTests
{
    [TestMethod]
    public void Commodities_HaveOrderedPositiveClosesForEveryCommodity()
    {
        var history = new EmbeddedCommodityPrices().History;

        foreach (var commodity in CommodityCatalog.All)
        {
            Assert.IsTrue(history.TryGetValue(commodity.Code, out var candles), commodity.Code);
            Assert.IsTrue(candles!.Count > 100, commodity.Code);
            Assert.IsTrue(candles.All(candle => candle.Close > 0m), commodity.Code);
            Assert.IsTrue(candles.Zip(candles.Skip(1)).All(pair => pair.First.Date < pair.Second.Date), commodity.Code);
        }
    }

    [TestMethod]
    public void BitcoinNetwork_HasOrderedDaysWithAHashRate()
    {
        var days = new EmbeddedBitcoinNetwork().History;

        Assert.IsTrue(days.Count > 1000);
        Assert.IsTrue(days.Zip(days.Skip(1)).All(pair => pair.First.Date < pair.Second.Date));
        Assert.IsTrue(days[^1].HashRateThs > 0m);
        Assert.IsTrue(days[^1].Difficulty > 0m);
    }
}
