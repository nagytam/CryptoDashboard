using CryptoDashboard.Charts;

namespace CryptoDashboard.Components;

/// <summary>A chart range: the years counted back from the latest date, or null for all the history.</summary>
public sealed record EconomyRangeOption(string Label, int? Years);

public static class EconomyRanges
{
    public static readonly EconomyRangeOption[] All =
    [
        new("1Y", 1),
        new("5Y", 5),
        new("10Y", 10),
        new("20Y", 20),
        new("All", null),
    ];
}

/// <summary>Which lines the economy chart shows. Each flag is set by its checkbox. The yields are off until they are chosen.</summary>
public sealed record EconomySeriesSelection(bool Money, bool Debt, bool Inflation, bool Price, bool RiskFree = false);

/// <summary>One US Treasury yield line of the economy chart: its maturity in years and its points in the chart's window.</summary>
public sealed record YieldLine(int Years, List<ChartPoint> Points);

/// <summary>One cell of the correlation matrix: the text shown and the inline style that tints it.</summary>
public sealed record CorrelationCellView(string Text, string Style);
