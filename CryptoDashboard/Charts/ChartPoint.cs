using CryptoDashboard.Domain.Simulation;

namespace CryptoDashboard.Charts;

/// <summary>A point in the shape the Syncfusion line series binds to.</summary>
public sealed record ChartPoint(DateTime Date, double Value)
{
    public static ChartPoint From(EquityPoint point) => new(point.Date.ToDateTime(TimeOnly.MinValue), (double)point.Value);
}
