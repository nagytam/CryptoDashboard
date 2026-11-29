using System.Runtime.CompilerServices;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

/// <summary>A feed that sends the given ticks, then stays open until it is cancelled.</summary>
internal sealed class FakeRealtimeFeed(params LiveTick[] ticks) : IRealtimePriceFeed
{
    public List<IReadOnlyList<string>> Requests { get; } = [];

    public async IAsyncEnumerable<LiveTick> StreamAsync(
        IReadOnlyList<string> symbols,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Requests.Add(symbols);

        foreach (var tick in ticks.Where(tick => symbols.Contains(tick.Symbol)))
        {
            yield return tick;
        }

        await Task.Delay(Timeout.Infinite, cancellationToken);
    }
}

[TestClass]
public class LivePriceServiceTests
{
    private static LiveTick Tick(string symbol, decimal price) =>
        new(symbol, price, 0m, price, price, 1m, price, DateTime.UtcNow);

    [TestMethod]
    public async Task Subscribe_KeepsTheLatestTickPerSymbol()
    {
        var feed = new FakeRealtimeFeed(Tick("BTCUSDT", 1m), Tick("ETHUSDT", 2m), Tick("BTCUSDT", 3m));
        var service = new LivePriceService(feed);
        var changes = 0;
        service.Changed += () => changes++;

        service.Subscribe(["BTCUSDT", "ETHUSDT"]);
        await WaitUntilAsync(() => changes >= 3);

        Assert.AreEqual(3m, service.Latest["BTCUSDT"].Price);
        Assert.AreEqual(2m, service.Latest["ETHUSDT"].Price);
        Assert.AreEqual(LiveFeedState.Live, service.State);

        service.Stop();
    }

    [TestMethod]
    public async Task Subscribe_WithTheSameSymbols_DoesNotRestartTheStream()
    {
        var feed = new FakeRealtimeFeed();
        var service = new LivePriceService(feed);

        service.Subscribe(["ETHUSDT", "BTCUSDT"]);
        service.Subscribe(["BTCUSDT", "ETHUSDT"]);
        await WaitUntilAsync(() => feed.Requests.Count >= 1);
        await Task.Delay(50);

        Assert.AreEqual(1, feed.Requests.Count);

        service.Stop();
    }

    [TestMethod]
    public async Task Stop_ReturnsToStoppedAndKeepsTheLastTicks()
    {
        var feed = new FakeRealtimeFeed(Tick("BTCUSDT", 5m));
        var service = new LivePriceService(feed);
        var changes = 0;
        service.Changed += () => changes++;

        service.Subscribe(["BTCUSDT"]);
        await WaitUntilAsync(() => service.State == LiveFeedState.Live);

        service.Stop();

        Assert.AreEqual(LiveFeedState.Stopped, service.State);
        Assert.AreEqual(5m, service.Latest["BTCUSDT"].Price);
    }

    [TestMethod]
    public async Task Subscribe_DropsTicksOfSymbolsNoLongerSubscribed()
    {
        var feed = new FakeRealtimeFeed(Tick("BTCUSDT", 1m), Tick("XRPUSDT", 2m));
        var service = new LivePriceService(feed);

        service.Subscribe(["BTCUSDT", "XRPUSDT"]);
        await WaitUntilAsync(() => service.Latest.Count == 2);

        service.Subscribe(["BTCUSDT"]);

        Assert.IsFalse(service.Latest.ContainsKey("XRPUSDT"));
        Assert.IsTrue(service.Latest.ContainsKey("BTCUSDT"));

        service.Stop();
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        Assert.IsTrue(condition(), "The condition was not met in time.");
    }
}
