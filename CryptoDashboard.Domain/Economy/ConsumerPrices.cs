namespace CryptoDashboard.Domain.Economy;

/// <summary>One observation of a consumer price index series.</summary>
public sealed record ConsumerPricePoint(DateOnly Date, decimal Value);

/// <summary>
/// A consumer price index series in ascending date order. <see cref="Unit"/> names what <see cref="ConsumerPricePoint.Value"/>
/// counts, for example "index, 1982-1984 = 100".
/// </summary>
public sealed record ConsumerPriceHistory(string Code, string Name, string Unit, IReadOnlyList<ConsumerPricePoint> Points)
{
    public ConsumerPricePoint? Latest => Points.Count > 0 ? Points[^1] : null;
}
