using System.Globalization;
using CryptoDashboard.Charts;

namespace CryptoDashboard.Components;

/// <summary>A chart range: the years counted back from the latest rate day, or null for all the history.</summary>
public sealed record CurrencyChartRange(string Label, int? Years);

public static class CurrencyChartRanges
{
    public static readonly CurrencyChartRange[] All =
    [
        new("1Y", 1),
        new("5Y", 5),
        new("10Y", 10),
        new("All", null),
    ];
}

/// <summary>One charted currency: its code and its points over the chosen range.</summary>
public sealed record CurrencyChartLine(string Code, IReadOnlyList<ChartPoint> Points);

public static class CurrencyFormat
{
    /// <summary>A number with thousands separators and a fixed number of decimals, always with a dot as the separator.</summary>
    public static string Amount(decimal value, int decimals = 2) =>
        value.ToString("#,##0." + new string('0', decimals), CultureInfo.InvariantCulture);
}
