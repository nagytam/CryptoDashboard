using CryptoDashboard.Application.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class RealtimeSubscriptionsTests
{
    [TestMethod]
    public void Owners_ShareOneStream_AndLeavingOneKeepsTheOthers()
    {
        var feed = new FakeRealtimeFeed("Binance");
        var service = new LivePriceService([feed]);
        var subscriptions = new RealtimeSubscriptions(service);

        subscriptions.Set(RealtimeOwners.LivePage, ["BTCUSDT"], ["Binance"]);
        subscriptions.Set(RealtimeOwners.WatchAndAlerts, ["ETHUSDT", "BTCUSDT"], ["Binance"]);

        CollectionAssert.AreEqual(new[] { "BTCUSDT", "ETHUSDT" }, feed.Requests.Last().ToArray());

        subscriptions.Clear(RealtimeOwners.LivePage);

        CollectionAssert.AreEqual(new[] { "BTCUSDT", "ETHUSDT" }, feed.Requests.Last().ToArray(),
            "the coin still needed by the alerts keeps streaming");
        Assert.AreNotEqual(LiveFeedState.Stopped, service.State, "the stream is still open for the alerts");

        subscriptions.Clear(RealtimeOwners.WatchAndAlerts);
        Assert.AreEqual(LiveFeedState.Stopped, service.State, "no owner needs a stream, so it stops");
    }

    [TestMethod]
    public void AnOwnerWithoutSymbolsOrSources_IsNotSubscribed()
    {
        var feed = new FakeRealtimeFeed("Binance");
        var service = new LivePriceService([feed]);
        var subscriptions = new RealtimeSubscriptions(service);

        subscriptions.Set(RealtimeOwners.Portfolio, [], ["Binance"]);
        subscriptions.Set(RealtimeOwners.Portfolio, ["BTCUSDT"], []);

        Assert.AreEqual(0, feed.Requests.Count);
        Assert.AreEqual(0, subscriptions.SymbolsOf(RealtimeOwners.Portfolio).Count);
    }
}
