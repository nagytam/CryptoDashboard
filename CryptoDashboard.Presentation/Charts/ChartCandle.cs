using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Charts;

/// <summary>
/// A candle in the shape the Syncfusion chart binds to: a DateTime x value and double y values.
/// </summary>
public sealed record ChartCandle(DateTime Date, double Open, double High, double Low, double Close, double Volume)
{
    public static ChartCandle From(CoinPrice candle) => new(
        candle.Date.ToDateTime(TimeOnly.MinValue),
        (double)candle.Open,
        (double)candle.High,
        (double)candle.Low,
        (double)candle.Close,
        (double)candle.Volume);
}
