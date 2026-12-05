namespace CryptoDashboard.Domain.Derivatives;

/// <summary>
/// One day of one perpetual-futures market on Binance (the USDT-margined contract of the same symbol).
/// <see cref="FundingRate"/> is the average of the funding rates settled that day, as a fraction (0.0001 is 0.01%) per funding interval.
/// <see cref="OpenInterestUsd"/> is the open interest at the end of the day, in US dollars.
/// <see cref="LongShortRatio"/> is the ratio of accounts with a long position to accounts with a short one.
/// A value is null when the source had none for that day.
/// </summary>
public sealed record DerivativesDay(
    DateOnly Date,
    string Symbol,
    decimal? FundingRate,
    decimal? OpenInterestUsd,
    decimal? LongShortRatio)
{
    /// <summary>The funding rate of a day as a yearly rate, assuming the usual three settlements a day.</summary>
    public decimal? AnnualizedFunding => FundingRate is { } rate ? rate * 3m * 365m : null;
}

/// <summary>The series of the derivatives page that can be charted.</summary>
public enum DerivativesMetric
{
    AnnualizedFunding,
    OpenInterest,
    LongShortRatio,
}

public static class DerivativesMetrics
{
    /// <summary>The value of a metric on a day, or null when that day has none.</summary>
    public static decimal? ValueOf(DerivativesDay day, DerivativesMetric metric) => metric switch
    {
        DerivativesMetric.AnnualizedFunding => day.AnnualizedFunding,
        DerivativesMetric.OpenInterest => day.OpenInterestUsd,
        DerivativesMetric.LongShortRatio => day.LongShortRatio,
        _ => throw new ArgumentOutOfRangeException(nameof(metric), metric, null),
    };
}
