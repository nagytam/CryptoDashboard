namespace CryptoDashboard.Application.Formatting;

/// <summary>Tells whether the newest daily price is too old to show without a warning.</summary>
public static class DataFreshness
{
    /// <summary>
    /// The newest candle is the close of a finished UTC day, so it is normally one day old. The price update runs
    /// every hour, so a candle more than three days old means the update has stopped or failed.
    /// </summary>
    public const int MaxAgeDays = 3;

    public static bool IsStale(DateOnly newestCandle, DateOnly today) =>
        today.DayNumber - newestCandle.DayNumber > MaxAgeDays;

    /// <summary>
    /// The age, in days, after which a hand-compiled snapshot (a catalog or a survey that is edited by hand, not
    /// refreshed by the price update) is shown with a warning. Such snapshots are compiled every few months.
    /// </summary>
    public const int MaxSnapshotAgeDays = 180;

    public static bool IsSnapshotOld(DateOnly asOf, DateOnly today) =>
        today.DayNumber - asOf.DayNumber > MaxSnapshotAgeDays;
}
