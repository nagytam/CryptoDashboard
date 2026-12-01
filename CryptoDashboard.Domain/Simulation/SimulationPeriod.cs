using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Domain.Simulation;

/// <summary>
/// Which days a simulation covers. The strategies are computed on the candles up to the To date, so their indicators
/// are warmed up before the period starts; trading begins on the period's start.
/// </summary>
public static class SimulationPeriod
{
    /// <summary>
    /// The first day traded. A From date wins. Otherwise the period ends at the To date (or the latest day) and
    /// starts <paramref name="rangeDays"/> days before it. Null means the whole history.
    /// </summary>
    public static DateOnly? Start(DateOnly latest, DateOnly? from, DateOnly? to, int? rangeDays)
    {
        if (from is { } start)
        {
            return start;
        }

        var end = to ?? latest;
        return rangeDays is { } days ? end.AddDays(-days) : null;
    }

    /// <summary>The candles from the start of the history up to the To date, when there is one.</summary>
    public static IReadOnlyList<CoinPrice> ThroughEnd(IEnumerable<CoinPrice> candles, DateOnly? to) =>
        candles.Where(c => to is not { } end || c.Date <= end).ToList();

    /// <summary>The candles from the From date up to the To date, each bound applied only when it is set.</summary>
    public static IReadOnlyList<CoinPrice> Between(IEnumerable<CoinPrice> candles, DateOnly? from, DateOnly? to) =>
        candles
            .Where(c => from is not { } start || c.Date >= start)
            .Where(c => to is not { } end || c.Date <= end)
            .ToList();
}
