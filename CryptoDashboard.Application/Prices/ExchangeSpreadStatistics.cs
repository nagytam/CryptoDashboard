using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Prices;

/// <summary>One day both exchanges have a close for: their two closes and the difference between them, in percent of the second.</summary>
/// <param name="Date">The day of both candles.</param>
/// <param name="FirstClose">The close on the first exchange.</param>
/// <param name="SecondClose">The close on the second exchange.</param>
/// <param name="SpreadPercent">(first - second) / second in percent: positive when the first exchange is dearer.</param>
public sealed record SpreadPoint(DateOnly Date, decimal FirstClose, decimal SecondClose, decimal SpreadPercent);

/// <summary>
/// The daily difference between the closes of the same coin on two exchanges. Kept free of UI code so it can be tested directly.
/// The two exchanges quote different currencies (USDT and USD), so the spread also contains the USDT/USD rate.
/// </summary>
public static class ExchangeSpreadStatistics
{
    /// <summary>
    /// The spread on every day that both histories have a candle with a non-zero second close, in date order.
    /// </summary>
    public static IReadOnlyList<SpreadPoint> Between(IReadOnlyList<CoinPrice> first, IReadOnlyList<CoinPrice> second)
    {
        var secondByDate = second.ToDictionary(candle => candle.Date, candle => candle.Close);
        var result = new List<SpreadPoint>();
        foreach (var candle in first)
        {
            if (secondByDate.TryGetValue(candle.Date, out var secondClose) && secondClose != 0)
            {
                result.Add(new SpreadPoint(candle.Date, candle.Close, secondClose, (candle.Close - secondClose) / secondClose * 100m));
            }
        }

        return result;
    }

    /// <summary>The average of the absolute spread over the given points, in percent. Null when there are none.</summary>
    public static decimal? MeanAbsolutePercent(IReadOnlyList<SpreadPoint> points) =>
        points.Count == 0 ? null : points.Average(point => Math.Abs(point.SpreadPercent));

    /// <summary>The points of the last <paramref name="days"/> days counted back from the latest point, or all of them when days is null.</summary>
    public static IReadOnlyList<SpreadPoint> Window(IReadOnlyList<SpreadPoint> points, int? days)
    {
        if (points.Count == 0 || days is null)
        {
            return points;
        }

        var start = points[^1].Date.AddDays(-days.Value);
        return points.Where(point => point.Date >= start).ToList();
    }
}
