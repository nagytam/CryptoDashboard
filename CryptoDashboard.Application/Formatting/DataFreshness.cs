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
}
