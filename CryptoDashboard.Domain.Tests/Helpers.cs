using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Simulation;

namespace CryptoDashboard.Domain.Tests;

internal static class Candles
{
    /// <summary>A candle on the given day after 2024-01-01 with the given open and close.</summary>
    public static CoinPrice Day(int index, decimal open, decimal close) =>
        new(new DateOnly(2024, 1, 1).AddDays(index), open, Math.Max(open, close), Math.Min(open, close), close, 1000m);

    /// <summary>One candle per day from 2024-01-01 whose open and close are the same price.</summary>
    public static List<CoinPrice> Closes(params decimal[] closes) =>
        closes.Select((close, index) => Day(index, close, close)).ToList();
}

/// <summary>A strategy with a fixed decision for every day, so the simulator can be tested on its own.</summary>
internal sealed class FixedStrategy(params bool[] desired) : ITradingStrategy
{
    public string Name => "Fixed";

    public IReadOnlyList<bool> DesiredPositions(IReadOnlyList<CoinPrice> candles) => desired;
}
