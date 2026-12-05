namespace CryptoDashboard.Domain.Mempool;

/// <summary>
/// One day's snapshot of the Bitcoin mempool and the Lightning Network, from mempool.space. The figures are the values
/// at the time of the run that wrote the day, so they are not daily averages. A value is null when the source had none.
/// </summary>
/// <param name="FastestFeeSatVb">The fee for the next block, in satoshis per virtual byte.</param>
/// <param name="HalfHourFeeSatVb">The fee for a confirmation within about half an hour.</param>
/// <param name="HourFeeSatVb">The fee for a confirmation within about an hour.</param>
/// <param name="EconomyFeeSatVb">The lowest fee the node estimates will confirm eventually.</param>
/// <param name="MempoolTransactions">The number of unconfirmed transactions waiting in the mempool.</param>
/// <param name="MempoolVsizeMvb">The total virtual size of those transactions, in megavirtual bytes.</param>
/// <param name="LightningNodes">The number of Lightning nodes.</param>
/// <param name="LightningChannels">The number of Lightning channels.</param>
/// <param name="LightningCapacityBtc">The total capacity of the public Lightning channels, in bitcoin.</param>
public sealed record BitcoinMempoolDay(
    DateOnly Date,
    decimal? FastestFeeSatVb,
    decimal? HalfHourFeeSatVb,
    decimal? HourFeeSatVb,
    decimal? EconomyFeeSatVb,
    decimal? MempoolTransactions,
    decimal? MempoolVsizeMvb,
    decimal? LightningNodes,
    decimal? LightningChannels,
    decimal? LightningCapacityBtc);

/// <summary>The series of the mempool page that can be charted.</summary>
public enum MempoolMetric
{
    FastestFee,
    HourFee,
    EconomyFee,
    MempoolTransactions,
    MempoolVsize,
    LightningCapacity,
}

public static class MempoolMetrics
{
    /// <summary>The value of a metric on a day, or null when that day has none.</summary>
    public static decimal? ValueOf(BitcoinMempoolDay day, MempoolMetric metric) => metric switch
    {
        MempoolMetric.FastestFee => day.FastestFeeSatVb,
        MempoolMetric.HourFee => day.HourFeeSatVb,
        MempoolMetric.EconomyFee => day.EconomyFeeSatVb,
        MempoolMetric.MempoolTransactions => day.MempoolTransactions,
        MempoolMetric.MempoolVsize => day.MempoolVsizeMvb,
        MempoolMetric.LightningCapacity => day.LightningCapacityBtc,
        _ => throw new ArgumentOutOfRangeException(nameof(metric), metric, null),
    };
}
