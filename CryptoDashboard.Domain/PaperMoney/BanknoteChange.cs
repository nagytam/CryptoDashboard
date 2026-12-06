namespace CryptoDashboard.Domain.PaperMoney;

/// <summary>
/// Breaks an amount into banknotes of a currency's denominations, using as few notes as possible.
/// The amounts are whole units of the currency. The rule is exact: it finds a payment with the fewest notes
/// whenever one exists, even for denomination sets where the greedy choice from the largest note would fail
/// (for example 2, 5 and 10, where 6 needs three 2s).
/// </summary>
public static class BanknoteChange
{
    /// <summary>The largest amount the rule works on. It keeps the table it builds small.</summary>
    public const long MaxAmount = 100_000;

    /// <summary>
    /// The fewest notes that add up to <paramref name="amount"/>, as a count per denomination, or <c>null</c> when
    /// no combination of the denominations makes the amount exactly. A zero amount needs no notes.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The amount is negative or above <see cref="MaxAmount"/>.</exception>
    public static IReadOnlyDictionary<long, int>? Make(long amount, IEnumerable<long> denominations)
    {
        if (amount < 0 || amount > MaxAmount)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "The amount must be between 0 and MaxAmount.");
        }

        var values = denominations.Where(value => value > 0).Distinct().OrderBy(value => value).ToArray();

        // best[a] is the fewest notes that make exactly a; choice[a] is one denomination of such a payment.
        var best = new int[amount + 1];
        var choice = new long[amount + 1];
        Array.Fill(best, int.MaxValue);
        best[0] = 0;

        for (long total = 1; total <= amount; total++)
        {
            foreach (var value in values)
            {
                if (value > total || best[total - value] == int.MaxValue)
                {
                    continue;
                }

                if (best[total - value] + 1 < best[total])
                {
                    best[total] = best[total - value] + 1;
                    choice[total] = value;
                }
            }
        }

        if (best[amount] == int.MaxValue)
        {
            return null;
        }

        var counts = new Dictionary<long, int>();
        for (var rest = amount; rest > 0; rest -= choice[rest])
        {
            counts[choice[rest]] = counts.GetValueOrDefault(choice[rest]) + 1;
        }

        return counts;
    }
}
