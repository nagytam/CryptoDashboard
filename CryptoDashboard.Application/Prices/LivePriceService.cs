using System.Collections.Concurrent;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Prices;

public enum LiveFeedState
{
    Stopped,
    Connecting,
    Live,
    Failed,
}

/// <summary>
/// Keeps the latest realtime tick of each subscribed coin. Pages call <see cref="Subscribe"/> with the coins
/// they show and read <see cref="Latest"/>; <see cref="Changed"/> fires on every tick. Changed is raised on the
/// thread that received the tick, so a UI must marshal back to its own context.
/// </summary>
public sealed class LivePriceService
{
    private readonly IRealtimePriceFeed _feed;
    private readonly ConcurrentDictionary<string, LiveTick> _latest = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    private CancellationTokenSource? _cancellation;
    private string[] _symbols = [];

    public LivePriceService(IRealtimePriceFeed feed)
    {
        _feed = feed;
    }

    public event Action? Changed;

    public LiveFeedState State { get; private set; } = LiveFeedState.Stopped;

    /// <summary>The newest tick per symbol. Only symbols that have received a tick are present.</summary>
    public IReadOnlyDictionary<string, LiveTick> Latest => _latest;

    /// <summary>
    /// Starts streaming the given symbols, or restarts the stream when the set changes. Ticks of symbols that are
    /// no longer subscribed are dropped.
    /// </summary>
    public void Subscribe(IEnumerable<string> symbols)
    {
        var wanted = symbols.Distinct(StringComparer.Ordinal).OrderBy(s => s, StringComparer.Ordinal).ToArray();

        lock (_gate)
        {
            if (_cancellation is not null && wanted.SequenceEqual(_symbols, StringComparer.Ordinal))
            {
                return;
            }

            _cancellation?.Cancel();
            _cancellation?.Dispose();

            foreach (var symbol in _latest.Keys.Where(symbol => !wanted.Contains(symbol, StringComparer.Ordinal)))
            {
                _latest.TryRemove(symbol, out _);
            }

            _symbols = wanted;
            _cancellation = new CancellationTokenSource();
            _ = RunAsync(wanted, _cancellation.Token);
        }
    }

    /// <summary>Stops the stream and keeps the last ticks.</summary>
    public void Stop()
    {
        lock (_gate)
        {
            _cancellation?.Cancel();
            _cancellation?.Dispose();
            _cancellation = null;
            _symbols = [];
            SetState(LiveFeedState.Stopped);
        }
    }

    private async Task RunAsync(string[] symbols, CancellationToken cancellationToken)
    {
        if (symbols.Length == 0)
        {
            return;
        }

        SetState(LiveFeedState.Connecting);

        try
        {
            await foreach (var tick in _feed.StreamAsync(symbols, cancellationToken))
            {
                // A tick already in flight when the stream was restarted must not revive a dropped symbol.
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                _latest[tick.Symbol] = tick;
                SetState(LiveFeedState.Live);
                Changed?.Invoke();
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Stopped or restarted with other symbols.
        }
        catch (Exception)
        {
            SetState(LiveFeedState.Failed);
        }
    }

    private void SetState(LiveFeedState state)
    {
        if (State == state)
        {
            return;
        }

        State = state;
        Changed?.Invoke();
    }
}
