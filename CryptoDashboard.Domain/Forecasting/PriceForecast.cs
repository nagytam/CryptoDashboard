namespace CryptoDashboard.Domain.Forecasting;

/// <summary>One forecast day: the expected close and the confidence band around it.</summary>
/// <remarks>Lower and upper bounds always enclose the expected value.</remarks>
public sealed record ForecastPoint(DateOnly Date, decimal Expected, decimal LowerBound, decimal UpperBound);

/// <summary>
/// A forecast of the daily close of one coin. The points run on consecutive days, starting the day after the
/// last observed candle.
/// </summary>
public sealed record PriceForecast(
    string Symbol,
    string Name,
    DateOnly LastObservedDate,
    decimal LastClose,
    IReadOnlyList<ForecastPoint> Points);
