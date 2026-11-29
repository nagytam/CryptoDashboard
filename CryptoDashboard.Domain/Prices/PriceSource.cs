namespace CryptoDashboard.Domain.Prices;

/// <summary>Where a price history comes from.</summary>
public sealed record PriceSource(string Name, string Url);

/// <summary>The price sources the application knows about.</summary>
public static class PriceSources
{
    /// <summary>The source of every embedded history: CryptoUpdater downloads the daily candles from Yahoo Finance.</summary>
    public static readonly PriceSource YahooFinance = new("Yahoo Finance", "https://finance.yahoo.com/");

    /// <summary>
    /// The source of the embedded Binance history: CryptoUpdater downloads the daily USDT candles from Binance's public
    /// market data API. Named apart from the Binance live feed, because the name is the key the settings store.
    /// </summary>
    public static readonly PriceSource BinanceDaily = new("Binance Daily", "https://www.binance.com/");

    /// <summary>
    /// The source of the embedded Coinbase history: CryptoUpdater downloads the daily USD candles from Coinbase's public
    /// market data API. Named apart from the Coinbase live feed, for the same reason as Binance Daily.
    /// </summary>
    public static readonly PriceSource CoinbaseDaily = new("Coinbase Daily", "https://www.coinbase.com/");

    /// <summary>The daily sources, each with its own embedded history.</summary>
    public static readonly IReadOnlyList<PriceSource> DailyHistory = [YahooFinance, BinanceDaily, CoinbaseDaily];

    /// <summary>Every source the price history selector lists: the history sources and the live price feeds.</summary>
    public static readonly IReadOnlyList<PriceSource> All =
        [.. DailyHistory, .. RealtimeSources.All.Select(source => new PriceSource(source.Name, source.Url))];

    /// <summary>Whether daily candles exist for the source. Only the embedded daily histories have them.</summary>
    public static bool HasDailyHistory(PriceSource source) => DailyHistory.Contains(source);
}
