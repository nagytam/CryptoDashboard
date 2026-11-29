using CryptoDashboard.Domain.Forecasting;

namespace CryptoDashboard.Charts;

/// <summary>
/// A forecast day in the shape the Syncfusion series bind to: the expected close for the line,
/// and the confidence band for the range series.
/// </summary>
public sealed record ChartForecastPoint(DateTime Date, double Expected, double Low, double High)
{
    public static ChartForecastPoint From(ForecastPoint point) => new(
        point.Date.ToDateTime(TimeOnly.MinValue),
        (double)point.Expected,
        (double)point.LowerBound,
        (double)point.UpperBound);
}
