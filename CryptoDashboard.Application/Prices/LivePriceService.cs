using System.Collections.Concurrent;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Prices;

public enum LiveFeedState
{
    Stopped,
    Connecting,
    Live,
    Failed,

    /// <summary>The connection dropped or failed, and the feed is trying again.</summary>
    Reconnecting,
}

/// <summary>
/// Keeps the latest realtime tick of each subscribed coin, fetched from every selected data source at once.
/// Pages call <see cref="Subscribe"/> with the coins and the sources they want and read <see cref="Latest"/>.
/// When several sources send the same coin, the newest tick wins and <see cref="LiveTick.Source"/> says which one.
/// <see cref="Changed"/> fires on every tick and state change. It is raised on the thread that received the
/// tick, so a UI must marshal back to its own context.
/// </summary>
public sealed class LivePriceService
{
    /// <summary>How many of the newest ticks per symbol are kept for the live chart.</summary>
    public const int HistoryLength = 300;

    private readonly IReadOnlyList<IRealtimePriceFeed> _feeds;
    private readonly ConcurrentDictionary<string, LiveTick> _latest = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Queue<LiveTick>> _history = new(StringComparer.Ordinal);
    private readonly Dictionary<string, LiveFeedState> _sourceStates = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    private CancellationTokenSource? _cancellation;
    private string[] _symbols = [];
    private string[] _sources = [];

    public LivePriceService(IEnumerable<IRealtimePriceFeed> feeds)
    {
        _feeds = feeds.ToList();
        foreach (var feed in _feeds)
        {
            var source = feed.SourceName;
            feed.Reconnecting += () => OnReconnecting(source);
        }
    }

    public event Action? Changed;

    /// <summary>The overall state: Live when any selected source is live, otherwise Connecting, otherwise Failed.</summary>
    public LiveFeedState State { get; private set; } = LiveFeedState.Stopped;

    /// <summary>The state of each selected source, by name.</summary>
    public IReadOnlyDictionary<string, LiveFeedState> GetSourceStates()
    {
        lock (_gate)
        {
            return new Dictionary<string, LiveFeedState>(_sourceStates, StringComparer.Ordinal);
        }
    }

    /// <summary>The newest tick per symbol. Only symbols that have received a tick are present.</summary>
    public IReadOnlyDictionary<string, LiveTick> Latest => _latest;

    /// <summary>
    /// The newest ticks of a symbol, oldest first, at most <see cref="HistoryLength"/>. The history of a symbol
    /// starts again whenever its stream is started, so a gap in the feed never shows as a continuous line.
    /// </summary>
    public IReadOnlyList<LiveTick> History(string symbol)
    {
        lock (_gate)
        {
            return _history.TryGetValue(symbol, out var ticks) ? ticks.ToArray() : [];
        }
    }

    /// <summary>
    /// Starts streaming the given symbols from every given source, or restarts the streams when either set
    /// changes. Ticks of symbols that are no longer subscribed are dropped.
    /// </summary>
    /// <exception cref="ArgumentException">A source name has no feed.</exception>
    public void Subscribe(IEnumerable<string> symbols, IEnumerable<string> sources)
    {
        var wantedSymbols = symbols.Distinct(StringComparer.Ordinal).OrderBy(s => s, StringComparer.Ordinal).ToArray();
        var wantedSources = sources.Distinct(StringComparer.Ordinal).OrderBy(s => s, StringComparer.Ordinal).ToArray();

        var unknown = wantedSources.FirstOrDefault(name => _feeds.All(feed => feed.SourceName != name));
        if (unknown is not null)
        {
            throw new ArgumentException($"No realtime feed is registered for the data source '{unknown}'.", nameof(sources));
        }

        lock (_gate)
        {
            if (_cancellation is not null
                && wantedSymbols.SequenceEqual(_symbols, StringComparer.Ordinal)
                && wantedSources.SequenceEqual(_sources, StringComparer.Ordinal))
            {
                return;
            }

            _cancellation?.Cancel();
            _cancellation?.Dispose();

            foreach (var symbol in _latest.Keys.Where(symbol => !wantedSymbols.Contains(symbol, StringComparer.Ordinal)))
            {
                _latest.TryRemove(symbol, out _);
            }

            // A history continues only for a symbol that was already streaming, not one that was stopped or is new.
            var ended = _history.Keys
                .Where(symbol => !wantedSymbols.Contains(symbol, StringComparer.Ordinal) || !_symbols.Contains(symbol, StringComparer.Ordinal))
                .ToList();
            foreach (var symbol in ended)
            {
                _history.Remove(symbol);
            }

            _symbols = wantedSymbols;
            _sources = wantedSources;
            _sourceStates.Clear();
            _cancellation = new CancellationTokenSource();

            if (wantedSymbols.Length == 0)
            {
                SetAggregateState();
                return;
            }

            foreach (var feed in _feeds.Where(feed => wantedSources.Contains(feed.SourceName, StringComparer.Ordinal)))
            {
                _sourceStates[feed.SourceName] = LiveFeedState.Connecting;
                _ = RunAsync(feed, wantedSymbols, _cancellation.Token);
            }

            SetAggregateState();
        }
    }

    /// <summary>
    /// Opens every stream of the current subscription again, with the same symbols and sources. The history of the
    /// symbols is kept. Does nothing when nothing is subscribed.
    /// </summary>
    public void Restart()
    {
        lock (_gate)
        {
            if (_cancellation is null)
            {
                return;
            }

            _cancellation.Cancel();
            _cancellation.Dispose();
            _cancellation = new CancellationTokenSource();
            _sourceStates.Clear();

            foreach (var feed in _feeds.Where(feed => _sources.Contains(feed.SourceName, StringComparer.Ordinal)))
            {
                _sourceStates[feed.SourceName] = LiveFeedState.Connecting;
                _ = RunAsync(feed, _symbols, _cancellation.Token);
            }

            SetAggregateState();
        }
    }

    /// <summary>Stops every stream and keeps the last ticks.</summary>
    public void Stop()
    {
        lock (_gate)
        {
            _cancellation?.Cancel();
            _cancellation?.Dispose();
            _cancellation = null;
            _symbols = [];
            _sources = [];
            _sourceStates.Clear();
            SetAggregateState();
        }
    }

    private async Task RunAsync(IRealtimePriceFeed feed, string[] symbols, CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var tick in feed.StreamAsync(symbols, cancellationToken))
            {
                // A tick already in flight when the streams were restarted must not revive a dropped symbol.
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                RecordTick(tick);
                SetSourceState(feed.SourceName, LiveFeedState.Live, cancellationToken);
                Changed?.Invoke();
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Stopped or restarted with other symbols or sources.
        }
        catch (Exception)
        {
            SetSourceState(feed.SourceName, LiveFeedState.Failed, cancellationToken);
        }
    }

    private void RecordTick(LiveTick tick)
    {
        lock (_gate)
        {
            _latest[tick.Symbol] = tick;

            if (!_history.TryGetValue(tick.Symbol, out var ticks))
            {
                ticks = new Queue<LiveTick>(HistoryLength);
                _history[tick.Symbol] = ticks;
            }

            ticks.Enqueue(tick);
            while (ticks.Count > HistoryLength)
            {
                ticks.Dequeue();
            }
        }
    }

    private void OnReconnecting(string source)
    {
        // Only a source of the current subscription shows the state; a feed stopped by a restart does not.
        lock (_gate)
        {
            if (_sourceStates.ContainsKey(source))
            {
                SetSourceState(source, LiveFeedState.Reconnecting, CancellationToken.None);
            }
        }
    }

    private void SetSourceState(string source, LiveFeedState state, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            // A stream that was cancelled by a restart must not write into the new subscription's state.
            if (cancellationToken.IsCancellationRequested || !_sourceStates.ContainsKey(source))
            {
                return;
            }

            if (_sourceStates[source] == state)
            {
                return;
            }

            _sourceStates[source] = state;
            SetAggregateState();
            Changed?.Invoke();
        }
    }

    /// <summary>Recomputes <see cref="State"/> from the sources and raises <see cref="Changed"/> when it moves. Call under the lock.</summary>
    private static LiveFeedState AggregateOf(List<LiveFeedState> states)
    {
        if (states.Count == 0)
        {
            return LiveFeedState.Stopped;
        }

        // The best state of any source wins.
        LiveFeedState[] byPriority = [LiveFeedState.Live, LiveFeedState.Reconnecting, LiveFeedState.Connecting];
        return byPriority.Where(states.Contains).DefaultIfEmpty(LiveFeedState.Failed).First();
    }

    private void SetAggregateState()
    {
        var states = _sourceStates.Values.ToList();
        var state = AggregateOf(states);

        if (State == state)
        {
            return;
        }

        State = state;
        Changed?.Invoke();
    }
}
