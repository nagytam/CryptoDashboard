namespace CryptoDashboard.Components;

/// <summary>A period of the coin's history, counted back from the latest candle, or null for all of it.</summary>
public sealed record CoinRangeOption(string Label, int? Days);

public static class CoinRanges
{
    public static readonly CoinRangeOption[] All =
    [
        new("1M", 30),
        new("3M", 91),
        new("6M", 182),
        new("1Y", 365),
        new("3Y", 1095),
        new("All", null),
    ];
}

/// <summary>One daily candle with its change versus the previous day.</summary>
public sealed record CoinHistoryRow(DateTime Date, decimal Open, decimal High, decimal Low, decimal Close, decimal Volume, decimal? ChangePercent);
