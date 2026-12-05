namespace CryptoDashboard.Domain.Solana;

/// <summary>
/// The Solana network on one day, read from a Solana RPC node at the time of the update.
/// </summary>
/// <param name="Date">The day the snapshot was taken.</param>
/// <param name="Epoch">The epoch the network is in.</param>
/// <param name="Slot">The current slot.</param>
/// <param name="Transactions">The transactions processed since genesis, without votes. The daily count is the difference between two days.</param>
/// <param name="TransactionsPerSecond">The average transactions a second over the last hour, without votes.</param>
/// <param name="SupplySol">The total supply, in SOL.</param>
/// <param name="CirculatingSol">The circulating supply, in SOL.</param>
/// <param name="Validators">The number of vote accounts, active and delinquent.</param>
public sealed record SolanaDay(
    DateOnly Date,
    long Epoch,
    long Slot,
    long Transactions,
    decimal TransactionsPerSecond,
    decimal SupplySol,
    decimal CirculatingSol,
    int Validators);

public static class SolanaStatistics
{
    /// <summary>
    /// The transactions of each day: the increase of the cumulative count from the day before. A day without the day before
    /// (a gap in the file) has no value, and the count is never negative: a reset of the counter gives no value either.
    /// </summary>
    public static IReadOnlyList<(DateOnly Date, long Transactions)> DailyTransactions(IReadOnlyList<SolanaDay> days)
    {
        var result = new List<(DateOnly, long)>();
        for (var i = 1; i < days.Count; i++)
        {
            var previous = days[i - 1];
            var current = days[i];
            if (current.Date.DayNumber - previous.Date.DayNumber == 1 && current.Transactions >= previous.Transactions)
            {
                result.Add((current.Date, current.Transactions - previous.Transactions));
            }
        }

        return result;
    }
}
