namespace CryptoDashboard.Domain.StockIndices;

/// <summary>Where the stock index data comes from. The name is the key the settings store.</summary>
public sealed record StockIndexSource(string Name, string Url);

/// <summary>The stock index sources the application knows about.</summary>
public static class StockIndexSources
{
    /// <summary>
    /// CryptoUpdater downloads the daily candles of each index in <see cref="StockIndexCatalog"/> from Yahoo Finance, and
    /// they are embedded in the app.
    /// </summary>
    public static readonly StockIndexSource YahooFinance = new("Yahoo Finance", "https://finance.yahoo.com/");

    public static readonly IReadOnlyList<StockIndexSource> All = [YahooFinance];
}
