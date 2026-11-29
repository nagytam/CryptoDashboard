namespace CryptoDashboard.Domain.Prices;

/// <summary>Where a price history comes from.</summary>
public sealed record PriceSource(string Name, string Url);

/// <summary>The price sources the application knows about.</summary>
public static class PriceSources
{
    /// <summary>The source of every embedded history: CryptoUpdater downloads the daily candles from Yahoo Finance.</summary>
    public static readonly PriceSource YahooFinance = new("Yahoo Finance", "https://finance.yahoo.com/");

    /// <summary>Every source the price history selector lists: the history source and the live price feeds.</summary>
    public static readonly IReadOnlyList<PriceSource> All =
        [YahooFinance, .. RealtimeSources.All.Select(source => new PriceSource(source.Name, source.Url))];

    /// <summary>Whether daily candles exist for the source. Only the embedded Yahoo Finance history has them.</summary>
    public static bool HasDailyHistory(PriceSource source) => source == YahooFinance;
}
