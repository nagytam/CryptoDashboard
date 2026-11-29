namespace CryptoDashboard.Domain.Economy;

/// <summary>One observation of the national debt series.</summary>
public sealed record NationalDebtPoint(DateOnly Date, decimal Value);

/// <summary>
/// The total public debt of a country in ascending date order. <see cref="Unit"/> names what
/// <see cref="NationalDebtPoint.Value"/> counts, for example "millions of USD".
/// </summary>
public sealed record NationalDebtHistory(string Code, string Name, string Unit, IReadOnlyList<NationalDebtPoint> Points)
{
    public NationalDebtPoint? Latest => Points.Count > 0 ? Points[^1] : null;
}
