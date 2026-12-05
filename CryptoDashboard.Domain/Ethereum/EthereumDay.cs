namespace CryptoDashboard.Domain.Ethereum;

/// <summary>
/// One day of the Ethereum network, from the Blockscout explorer. <see cref="Transactions"/> is the total of the day.
/// The gas and base fee figures are the values at the time of the run that wrote the day, so only the latest days have them.
/// A value is null when the source had none. The burn is not stored: the explorer has no free daily series of it.
/// </summary>
/// <param name="Transactions">The number of transactions in the day.</param>
/// <param name="GasSlowGwei">The gas price of a slow transaction, in gwei.</param>
/// <param name="GasAverageGwei">The average gas price, in gwei.</param>
/// <param name="GasFastGwei">The gas price of a fast transaction, in gwei.</param>
/// <param name="BaseFeeGwei">The base fee of the latest block, in gwei. The base fee is burned.</param>
public sealed record EthereumDay(
    DateOnly Date,
    decimal? Transactions,
    decimal? GasSlowGwei,
    decimal? GasAverageGwei,
    decimal? GasFastGwei,
    decimal? BaseFeeGwei);

/// <summary>The series of the Ethereum page that can be charted.</summary>
public enum EthereumMetric
{
    Transactions,
    GasAverage,
    BaseFee,
}

public static class EthereumMetrics
{
    /// <summary>The value of a metric on a day, or null when that day has none.</summary>
    public static decimal? ValueOf(EthereumDay day, EthereumMetric metric) => metric switch
    {
        EthereumMetric.Transactions => day.Transactions,
        EthereumMetric.GasAverage => day.GasAverageGwei,
        EthereumMetric.BaseFee => day.BaseFeeGwei,
        _ => throw new ArgumentOutOfRangeException(nameof(metric), metric, null),
    };
}
