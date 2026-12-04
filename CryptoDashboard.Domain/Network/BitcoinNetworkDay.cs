namespace CryptoDashboard.Domain.Network;

/// <summary>
/// One day of the Bitcoin network, as published by blockchain.info. A value is null when the source had none for that day.
/// </summary>
/// <param name="HashRateThs">The estimated hash rate, in terahashes per second.</param>
/// <param name="Difficulty">The mining difficulty.</param>
/// <param name="Transactions">The number of transactions in the day.</param>
/// <param name="FeesUsd">The total transaction fees paid in the day, in US dollars.</param>
/// <param name="UniqueAddresses">The number of unique addresses that were active in the day.</param>
public sealed record BitcoinNetworkDay(
    DateOnly Date,
    decimal? HashRateThs,
    decimal? Difficulty,
    decimal? Transactions,
    decimal? FeesUsd,
    decimal? UniqueAddresses);

/// <summary>The metrics of the Bitcoin network page, with the unit and the blockchain.info chart each one comes from.</summary>
public enum BitcoinNetworkMetric
{
    HashRate,
    Difficulty,
    Transactions,
    Fees,
    UniqueAddresses,
}

public static class BitcoinNetworkMetrics
{
    /// <summary>The value of a metric on a day, or null when that day has none.</summary>
    public static decimal? ValueOf(BitcoinNetworkDay day, BitcoinNetworkMetric metric) => metric switch
    {
        BitcoinNetworkMetric.HashRate => day.HashRateThs,
        BitcoinNetworkMetric.Difficulty => day.Difficulty,
        BitcoinNetworkMetric.Transactions => day.Transactions,
        BitcoinNetworkMetric.Fees => day.FeesUsd,
        BitcoinNetworkMetric.UniqueAddresses => day.UniqueAddresses,
        _ => throw new ArgumentOutOfRangeException(nameof(metric), metric, null),
    };
}
