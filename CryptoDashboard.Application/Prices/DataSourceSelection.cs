using CryptoDashboard.Application.Settings;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Prices;

/// <summary>
/// Reads the active data sources the user selected in Settings. Every reference to a data source on a page is built
/// from these, so only the active daily source and the active realtime source are named.
/// </summary>
public static class DataSourceSelection
{
    /// <summary>The active daily source as a list: empty only if the settings name no known daily source.</summary>
    public static IReadOnlyList<PriceSource> HistorySources(AppSettings settings) =>
        PriceSources.All.Where(source => PriceSources.HasDailyHistory(source)
            && string.Equals(source.Name, settings.DailySource, StringComparison.Ordinal)).ToList();

    /// <summary>The active realtime source as a list: empty only if the settings name no known realtime source.</summary>
    public static IReadOnlyList<RealtimeSource> LiveSources(AppSettings settings) =>
        RealtimeSources.All.Where(source => string.Equals(source.Name, settings.RealtimeSource, StringComparison.Ordinal)).ToList();
}
