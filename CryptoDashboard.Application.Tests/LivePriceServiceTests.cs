using System.Runtime.CompilerServices;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

/// <summary>A feed that sends the given ticks, then stays open until it is cancelled.</summary>
internal sealed class FakeRealtimeFeed(string sourceName, params LiveTick[] ticks) : IRealtimePriceFeed
{
    public List<IReadOnlyList<string>> Requests { get; } = [];

    public event Action? Reconnecting { add { } remove { } }

    public string SourceName { get; } = sourceName;

    public async IAsyncEnumerable<LiveTick> StreamAsync(
        IReadOnlyList<string> symbols,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Requests.Add(symbols);

        foreach (var tick in ticks.Where(tick => symbols.Contains(tick.Symbol) && tick.Source == SourceName))
        {
            yield return tick;
        }

        await Task.Delay(Timeout.Infinite, cancellationToken);
    }
}

/// <summary>A feed whose connection fails at once.</summary>
internal sealed class FailingRealtimeFeed(string sourceName) : IRealtimePriceFeed
{
    public string SourceName { get; } = sourceName;

    public event Action? Reconnecting { add { } remove { } }

    public async IAsyncEnumerable<LiveTick> StreamAsync(
        IReadOnlyList<string> symbols,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Yield();
        throw new InvalidOperationException("The connection failed.");
#pragma warning disable CS0162
        yield break;
#pragma warning restore CS0162
    }
}

/// <summary>A feed whose connection drops when the test says so. It stays open until it is cancelled.</summary>
internal sealed class DroppingRealtimeFeed(string sourceName) : IRealtimePriceFeed
{
    public string SourceName { get; } = sourceName;

    public event Action? Reconnecting;

    public void DropConnection() => Reconnecting?.Invoke();

    public async IAsyncEnumerable<LiveTick> StreamAsync(
        IReadOnlyList<string> symbols,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        yield break;
    }
}

[TestClass]
public class LivePriceServiceTests
{
    private const string Binance = "Binance";
    private const string Kraken = "Kraken";

    private static LiveTick Tick(string symbol, decimal price, string source = Binance) =>
        new(symbol, price, 0m, price, price, 1m, price, DateTime.UtcNow, source);

    [TestMethod]
    public async Task Subscribe_KeepsTheLatestTickPerSymbol()
    {
        var feed = new FakeRealtimeFeed(Binance, Tick("BTCUSDT", 1m), Tick("ETHUSDT", 2m), Tick("BTCUSDT", 3m));
        var service = new LivePriceService([feed]);
        var changes = 0;
        service.Changed += () => changes++;

        service.Subscribe(["BTCUSDT", "ETHUSDT"], [Binance]);
        await WaitUntilAsync(() => changes >= 3);

        Assert.AreEqual(3m, service.Latest["BTCUSDT"].Price);
        Assert.AreEqual(2m, service.Latest["ETHUSDT"].Price);
        Assert.AreEqual(LiveFeedState.Live, service.State);

        service.Stop();
    }

    [TestMethod]
    public async Task Subscribe_WithTheSameSymbols_DoesNotRestartTheStream()
    {
        var feed = new FakeRealtimeFeed(Binance);
        var service = new LivePriceService([feed]);

        service.Subscribe(["ETHUSDT", "BTCUSDT"], [Binance]);
        service.Subscribe(["BTCUSDT", "ETHUSDT"], [Binance]);
        await WaitUntilAsync(() => feed.Requests.Count >= 1);
        await Task.Delay(50);

        Assert.AreEqual(1, feed.Requests.Count);

        service.Stop();
    }

    [TestMethod]
    public async Task Stop_ReturnsToStoppedAndKeepsTheLastTicks()
    {
        var feed = new FakeRealtimeFeed(Binance, Tick("BTCUSDT", 5m));
        var service = new LivePriceService([feed]);
        var changes = 0;
        service.Changed += () => changes++;

        service.Subscribe(["BTCUSDT"], [Binance]);
        await WaitUntilAsync(() => service.State == LiveFeedState.Live);

        service.Stop();

        Assert.AreEqual(LiveFeedState.Stopped, service.State);
        Assert.AreEqual(5m, service.Latest["BTCUSDT"].Price);
    }

    [TestMethod]
    public async Task Subscribe_DropsTicksOfSymbolsNoLongerSubscribed()
    {
        var feed = new FakeRealtimeFeed(Binance, Tick("BTCUSDT", 1m), Tick("XRPUSDT", 2m));
        var service = new LivePriceService([feed]);

        service.Subscribe(["BTCUSDT", "XRPUSDT"], [Binance]);
        await WaitUntilAsync(() => service.Latest.Count == 2);

        service.Subscribe(["BTCUSDT"], [Binance]);

        Assert.IsFalse(service.Latest.ContainsKey("XRPUSDT"));
        Assert.IsTrue(service.Latest.ContainsKey("BTCUSDT"));

        service.Stop();
    }

    [TestMethod]
    public async Task Subscribe_FetchesFromEverySelectedSource()
    {
        var binance = new FakeRealtimeFeed(Binance, Tick("BTCUSDT", 1m), Tick("BTCUSDT", 2m, Binance));
        var kraken = new FakeRealtimeFeed(Kraken, Tick("BTCUSDT", 3m, Kraken));
        var service = new LivePriceService([binance, kraken]);
        var changes = 0;
        service.Changed += () => changes++;

        service.Subscribe(["BTCUSDT"], [Binance, Kraken]);
        await WaitUntilAsync(() => service.GetSourceStates().Values.All(state => state == LiveFeedState.Live));

        Assert.AreEqual(1, binance.Requests.Count);
        Assert.AreEqual(1, kraken.Requests.Count);
        Assert.AreEqual(LiveFeedState.Live, service.State);
        Assert.AreEqual(Kraken, service.Latest["BTCUSDT"].Source);

        service.Stop();
    }

    [TestMethod]
    public async Task Subscribe_DoesNotFetchFromUnselectedSources()
    {
        var binance = new FakeRealtimeFeed(Binance);
        var kraken = new FakeRealtimeFeed(Kraken);
        var service = new LivePriceService([binance, kraken]);

        service.Subscribe(["BTCUSDT"], [Kraken]);
        await WaitUntilAsync(() => kraken.Requests.Count >= 1);

        Assert.AreEqual(0, binance.Requests.Count);
        Assert.IsFalse(service.GetSourceStates().ContainsKey(Binance));

        service.Stop();
    }

    [TestMethod]
    public void Subscribe_RejectsASourceWithoutAFeed()
    {
        var service = new LivePriceService([new FakeRealtimeFeed(Binance)]);

        Assert.ThrowsExactly<ArgumentException>(() => service.Subscribe(["BTCUSDT"], ["Unknown"]));
        Assert.AreEqual(LiveFeedState.Stopped, service.State);
    }

    [TestMethod]
    public async Task Subscribe_WhenOneSourceFails_KeepsTheOthersLive()
    {
        var failing = new FailingRealtimeFeed(Kraken);
        var binance = new FakeRealtimeFeed(Binance, Tick("BTCUSDT", 1m));
        var service = new LivePriceService([failing, binance]);

        service.Subscribe(["BTCUSDT"], [Kraken, Binance]);
        await WaitUntilAsync(() => service.GetSourceStates()[Kraken] == LiveFeedState.Failed && service.State == LiveFeedState.Live);

        Assert.AreEqual(LiveFeedState.Live, service.GetSourceStates()[Binance]);

        service.Stop();
    }

    [TestMethod]
    public async Task History_KeepsTheTicksOldestFirst()
    {
        var feed = new FakeRealtimeFeed(Binance, Tick("BTCUSDT", 1m), Tick("ETHUSDT", 9m), Tick("BTCUSDT", 2m), Tick("BTCUSDT", 3m));
        var service = new LivePriceService([feed]);
        var changes = 0;
        service.Changed += () => changes++;

        service.Subscribe(["BTCUSDT", "ETHUSDT"], [Binance]);
        await WaitUntilAsync(() => changes >= 4);

        CollectionAssert.AreEqual(new[] { 1m, 2m, 3m }, service.History("BTCUSDT").Select(tick => tick.Price).ToArray());
        CollectionAssert.AreEqual(new[] { 9m }, service.History("ETHUSDT").Select(tick => tick.Price).ToArray());
        Assert.AreEqual(0, service.History("XRPUSDT").Count);

        service.Stop();
    }

    [TestMethod]
    public async Task History_KeepsOnlyTheNewestTicks()
    {
        var ticks = Enumerable.Range(1, LivePriceService.HistoryLength + 5).Select(i => Tick("BTCUSDT", i)).ToArray();
        var feed = new FakeRealtimeFeed(Binance, ticks);
        var service = new LivePriceService([feed]);
        var changes = 0;
        service.Changed += () => changes++;

        service.Subscribe(["BTCUSDT"], [Binance]);
        await WaitUntilAsync(() => changes >= ticks.Length);

        var history = service.History("BTCUSDT");
        Assert.AreEqual(LivePriceService.HistoryLength, history.Count);
        Assert.AreEqual(6m, history[0].Price);
        Assert.AreEqual((decimal)ticks.Length, history[^1].Price);

        service.Stop();
    }

    [TestMethod]
    public async Task History_StartsAgainAfterTheStreamWasStopped()
    {
        var feed = new FakeRealtimeFeed(Binance, Tick("BTCUSDT", 1m));
        var service = new LivePriceService([feed]);
        var changes = 0;
        service.Changed += () => changes++;

        service.Subscribe(["BTCUSDT"], [Binance]);
        await WaitUntilAsync(() => service.History("BTCUSDT").Count == 1);
        service.Stop();

        service.Subscribe(["BTCUSDT"], [Binance]);
        await WaitUntilAsync(() => service.History("BTCUSDT").Count == 1 && service.State == LiveFeedState.Live);

        Assert.AreEqual(1, service.History("BTCUSDT").Count);
        service.Stop();
    }

    [TestMethod]
    public void DroppedConnection_ShowsTheSourceAsReconnecting()
    {
        var feed = new DroppingRealtimeFeed(Binance);
        var service = new LivePriceService([feed]);

        service.Subscribe(["BTCUSDT"], [Binance]);
        feed.DropConnection();

        Assert.AreEqual(LiveFeedState.Reconnecting, service.GetSourceStates()[Binance]);
        Assert.AreEqual(LiveFeedState.Reconnecting, service.State);

        service.Stop();
    }

    [TestMethod]
    public async Task Restart_OpensTheStreamsAgainWithTheSameSymbols()
    {
        var feed = new FakeRealtimeFeed(Binance);
        var service = new LivePriceService([feed]);

        service.Subscribe(["BTCUSDT"], [Binance]);
        await WaitUntilAsync(() => feed.Requests.Count == 1);

        service.Restart();
        await WaitUntilAsync(() => feed.Requests.Count == 2);

        Assert.AreEqual(LiveFeedState.Connecting, service.GetSourceStates()[Binance]);
        CollectionAssert.AreEqual(new[] { "BTCUSDT" }, feed.Requests[1].ToArray());

        service.Stop();
    }

    [TestMethod]
    public void Restart_WithoutASubscription_DoesNothing()
    {
        var feed = new FakeRealtimeFeed(Binance);
        var service = new LivePriceService([feed]);

        service.Restart();

        Assert.AreEqual(LiveFeedState.Stopped, service.State);
        Assert.AreEqual(0, feed.Requests.Count);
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
