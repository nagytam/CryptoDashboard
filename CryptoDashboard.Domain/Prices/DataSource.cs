namespace CryptoDashboard.Domain.Prices;

/// <summary>How a data source delivers prices.</summary>
public enum DataSourceKind
{
    /// <summary>Daily candles. CryptoUpdater retrieves them and they are embedded in the web app.</summary>
    Daily,

    /// <summary>A live stream of ticks from an exchange.</summary>
    Realtime,
}

/// <summary>A named data source of one kind. The name is the key the settings store.</summary>
public sealed record DataSource(string Name, string Url, DataSourceKind Kind);

/// <summary>Every data source the application knows about, of both kinds.</summary>
public static class DataSources
{
    public static readonly IReadOnlyList<DataSource> All =
    [
        .. PriceSources.All
            .Where(PriceSources.HasDailyHistory)
            .Select(source => new DataSource(source.Name, source.Url, DataSourceKind.Daily)),
        .. RealtimeSources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.Realtime)),
    ];

    /// <summary>The sources of one kind, in declaration order.</summary>
    public static IReadOnlyList<DataSource> Of(DataSourceKind kind) =>
        All.Where(source => source.Kind == kind).ToList();
}
