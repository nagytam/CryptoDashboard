using CryptoDashboard.Application.Settings;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Prices;

/// <summary>
/// Reads the data sources the user selected in Settings. Every reference to a data source on a page is built from
/// these lists, so only the selected sources are named.
/// </summary>
public static class DataSourceSelection
{
    /// <summary>The selected sources that provide daily price history, in the order the history sources are declared.</summary>
    public static IReadOnlyList<PriceSource> HistorySources(AppSettings settings) =>
        PriceSources.All.Where(source => PriceSources.HasDailyHistory(source) && IsSelected(settings, source.Name)).ToList();

    /// <summary>The selected sources that stream live prices, in the order the realtime sources are declared.</summary>
    public static IReadOnlyList<RealtimeSource> LiveSources(AppSettings settings) =>
        RealtimeSources.All.Where(source => IsSelected(settings, source.Name)).ToList();

    private static bool IsSelected(AppSettings settings, string name) =>
        settings.DataSources.Contains(name, StringComparer.Ordinal);
}
