using System.Globalization;

namespace CryptoDashboard.Models;

/// <summary>One daily OHLCV candle.</summary>
public sealed record CoinPrice(DateOnly Date, decimal Open, decimal High, decimal Low, decimal Close, decimal Volume);

/// <summary>The full daily price history of one trading pair.</summary>
public sealed record CoinHistory(string Symbol, string Name, IReadOnlyList<CoinPrice> Candles)
{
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

    public static CoinPrice ParseLine(string line)
    {
        var parts = line.Split(';');
        return new CoinPrice(
            DateOnly.ParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture),
            decimal.Parse(parts[1], CultureInfo.InvariantCulture),
            decimal.Parse(parts[2], CultureInfo.InvariantCulture),
            decimal.Parse(parts[3], CultureInfo.InvariantCulture),
            decimal.Parse(parts[4], CultureInfo.InvariantCulture),
            decimal.Parse(parts[5], CultureInfo.InvariantCulture));
    }
}
