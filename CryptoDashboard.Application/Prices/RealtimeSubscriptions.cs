namespace CryptoDashboard.Application.Prices;

/// <summary>
/// Lets several parts of the app stream live prices at once. <see cref="LivePriceService"/> has one subscription,
/// so each part (an "owner", such as the Live prices page or the alerts) declares the symbols and sources it needs,
/// and this class subscribes to the union of all of them. Leaving one owner never stops the streams another owner
/// still needs. When no owner needs a stream, the streams stop.
/// </summary>
public sealed class RealtimeSubscriptions(LivePriceService feed)
{
    private readonly Dictionary<string, (string[] Symbols, string[] Sources)> _owners = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    /// <summary>Sets what one owner needs. An empty set of symbols or sources removes the owner.</summary>
    public void Set(string owner, IEnumerable<string> symbols, IEnumerable<string> sources)
    {
        var wantedSymbols = symbols.Where(symbol => !string.IsNullOrWhiteSpace(symbol)).Distinct(StringComparer.Ordinal).OrderBy(s => s, StringComparer.Ordinal).ToArray();
        var wantedSources = sources.Where(source => !string.IsNullOrWhiteSpace(source)).Distinct(StringComparer.Ordinal).OrderBy(s => s, StringComparer.Ordinal).ToArray();

        lock (_gate)
        {
            if (wantedSymbols.Length == 0 || wantedSources.Length == 0)
            {
                _owners.Remove(owner);
            }
            else
            {
                _owners[owner] = (wantedSymbols, wantedSources);
            }

            Apply();
        }
    }

    /// <summary>Removes one owner's needs. The other owners keep streaming.</summary>
    public void Clear(string owner) => Set(owner, [], []);

    /// <summary>The symbols one owner currently needs, or none.</summary>
    public IReadOnlyList<string> SymbolsOf(string owner)
    {
        lock (_gate)
        {
            return _owners.TryGetValue(owner, out var needs) ? needs.Symbols : [];
        }
    }

    /// <summary>Subscribes the feed to the union of the owners' symbols and sources, or stops it when there are none.</summary>
    private void Apply()
    {
        var symbols = _owners.Values.SelectMany(needs => needs.Symbols).Distinct(StringComparer.Ordinal).ToList();
        var sources = _owners.Values.SelectMany(needs => needs.Sources).Distinct(StringComparer.Ordinal).ToList();

        if (symbols.Count == 0 || sources.Count == 0)
        {
            feed.Stop();
        }
        else
        {
            feed.Subscribe(symbols, sources);
        }
    }
}

/// <summary>The owners of realtime subscriptions. Each part of the app uses its own name.</summary>
public static class RealtimeOwners
{
    /// <summary>The Live prices page: the coin it shows.</summary>
    public const string LivePage = "live-page";

    /// <summary>The watchlist and the price alerts, which are checked on every page.</summary>
    public const string WatchAndAlerts = "watch-and-alerts";

    /// <summary>The portfolio page: the coins it holds, while it values them at current prices.</summary>
    public const string Portfolio = "portfolio";
}
