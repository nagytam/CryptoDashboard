namespace CryptoUpdater;

/// <summary>A source of daily candles. Symbols are the local names used for file names, such as BTCUSDT.</summary>
internal interface ICandleSource
{
    /// <summary>The name used in the log, such as Yahoo.</summary>
    string Name { get; }

    /// <summary>
    /// True when the source has a candle for every day of the calendar (crypto markets), so a missing day is a gap in the
    /// data. False for an exchange that is closed on some days (stock markets close on weekends and holidays).
    /// </summary>
    bool TradesEveryDay { get; }

    /// <summary>The first day the source has a candle for the symbol, or null when the source has no such day.</summary>
    DateOnly? EarliestDay(string symbol);

    /// <summary>
    /// Whether the source lists the symbol at all. A symbol it does not list is skipped rather than counted as a failure,
    /// so a coin that one exchange does not quote does not fail the run.
    /// </summary>
    bool Lists(string symbol) => true;

    /// <summary>
    /// Returns the candles from "from" to "to", both inclusive. Each one is the day and its history line
    /// ("Date;Open;High;Low;Close;Volume").
    /// </summary>
    Task<List<(DateOnly Date, string Line)>> FetchAsync(string symbol, DateOnly from, DateOnly to);
}
