namespace CryptoDashboard.Domain.Economy;

/// <summary>One observation of a risk-free yield series: the yield in percent per year.</summary>
public sealed record RiskFreeRatePoint(DateOnly Date, decimal Yield);

/// <summary>
/// The yield of a US Treasury security of one maturity, in ascending date order. <see cref="Years"/> is the maturity,
/// and <see cref="Unit"/> names what <see cref="RiskFreeRatePoint.Yield"/> counts.
/// </summary>
public sealed record RiskFreeRateHistory(int Years, string Code, string Name, string Unit, IReadOnlyList<RiskFreeRatePoint> Points)
{
    public RiskFreeRatePoint? Latest => Points.Count > 0 ? Points[^1] : null;
}

/// <summary>The maturities of the risk-free benchmark, in years. Each one has its own yield series.</summary>
public static class RiskFreeRateTenors
{
    public static readonly IReadOnlyList<int> Years = [1, 5, 10, 20];
}
