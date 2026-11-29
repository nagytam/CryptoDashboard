namespace CryptoDashboard.Domain.Economy;

/// <summary>One observation of a money supply series.</summary>
public sealed record MoneySupplyPoint(DateOnly Date, decimal Value);

/// <summary>
/// A money supply series in ascending date order. <see cref="Unit"/> names what <see cref="MoneySupplyPoint.Value"/>
/// counts, for example "billions of USD".
/// </summary>
public sealed record MoneySupplyHistory(string Code, string Name, string Unit, IReadOnlyList<MoneySupplyPoint> Points)
{
    public MoneySupplyPoint? Latest => Points.Count > 0 ? Points[^1] : null;
}
