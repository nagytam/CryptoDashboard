namespace CryptoDashboard.Domain.Stocks;

/// <summary>Where the stock market data comes from. The name is the key the settings store.</summary>
public sealed record StockMarketSource(string Name, string Url);

/// <summary>The stock market sources the application knows about.</summary>
public static class StockMarketSources
{
    /// <summary>
    /// CryptoUpdater downloads the daily candles, the market capitalizations and the financial figures of the companies
    /// from Yahoo Finance, and they are embedded in the app.
    /// </summary>
    public static readonly StockMarketSource YahooFinance = new("Yahoo Finance", "https://finance.yahoo.com/");

    public static readonly IReadOnlyList<StockMarketSource> All = [YahooFinance];
}
