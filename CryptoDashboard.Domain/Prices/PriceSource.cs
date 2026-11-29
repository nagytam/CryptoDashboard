namespace CryptoDashboard.Domain.Prices;

/// <summary>Where a price history comes from.</summary>
public sealed record PriceSource(string Name, string Url);

/// <summary>The price sources the application knows about.</summary>
public static class PriceSources
{
    /// <summary>The source of every embedded history: CryptoUpdater downloads the daily candles from Yahoo Finance.</summary>
    public static readonly PriceSource YahooFinance = new("Yahoo Finance", "https://finance.yahoo.com/");

    public static readonly IReadOnlyList<PriceSource> All = [YahooFinance];
}
