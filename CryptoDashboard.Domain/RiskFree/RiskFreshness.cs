namespace CryptoDashboard.Domain.RiskFree;

/// <summary>Whether a snapshot of yields is too old to show without a warning.</summary>
public static class RiskFreshness
{
    /// <summary>A snapshot is stale once its latest observation is more than two months old.</summary>
    public static bool IsStale(DateOnly asOf, DateOnly today) => asOf.AddMonths(2) < today;
}
