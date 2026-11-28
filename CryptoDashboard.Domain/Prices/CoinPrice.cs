namespace CryptoDashboard.Domain.Prices;

/// <summary>One daily OHLCV candle.</summary>
public sealed record CoinPrice(DateOnly Date, decimal Open, decimal High, decimal Low, decimal Close, decimal Volume);

/// <summary>The full daily price history of one trading pair, in ascending date order.</summary>
public sealed record CoinHistory(string Symbol, string Name, IReadOnlyList<CoinPrice> Candles)
{
    /// <summary>The coin without its quote currency: "BTCUSDT" gives "BTC".</summary>
    public string CoinSymbol => Symbol.Replace("USDT", "");

    public CoinPrice? Latest => Candles.Count > 0 ? Candles[^1] : null;

    /// <summary>Percentage change of the close versus the given number of days earlier.</summary>
    public decimal? ChangePercent(int daysBack)
    {
        if (Candles.Count <= daysBack || Latest is null)
        {
            return null;
        }

        var previous = Candles[^(daysBack + 1)].Close;
        return previous == 0 ? null : (Latest.Close - previous) / previous * 100m;
    }
}
