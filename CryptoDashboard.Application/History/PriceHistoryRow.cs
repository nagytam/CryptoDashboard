using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.History;

/// <summary>One candle of a coin's history, as the history page and its exports show it.</summary>
public sealed record PriceHistoryRow(
    DateOnly Date,
    string Coin,
    string Source,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    decimal? ChangePercent,
    decimal Volume);

public static class PriceHistoryRows
{
    /// <summary>
    /// The candles of a coin in ascending date order. The change is the close versus the previous day's close,
    /// and null for the first candle or when the previous close is zero.
    /// </summary>
    public static IReadOnlyList<PriceHistoryRow> From(CoinHistory coin, PriceSource source)
    {
        var candles = coin.Candles;
        var rows = new List<PriceHistoryRow>(candles.Count);
        for (var i = 0; i < candles.Count; i++)
        {
            var candle = candles[i];
            decimal? change = null;
            if (i > 0 && candles[i - 1].Close != 0)
            {
                change = (candle.Close - candles[i - 1].Close) / candles[i - 1].Close * 100m;
            }

            rows.Add(new PriceHistoryRow(
                candle.Date, coin.CoinSymbol, source.Name,
                candle.Open, candle.High, candle.Low, candle.Close, change, candle.Volume));
        }

        return rows;
    }
}
