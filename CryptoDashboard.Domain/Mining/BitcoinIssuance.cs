namespace CryptoDashboard.Domain.Mining;

/// <summary>One halving: its number, the block height it takes effect at, and what the miners get and what has been issued by then.</summary>
/// <param name="Number">1 for the first halving, 2 for the second, and so on.</param>
/// <param name="Height">The first block with the lower subsidy.</param>
/// <param name="EstimatedDate">The day the block is expected, estimated from the target block interval.</param>
/// <param name="SubsidyAfter">The block subsidy from this halving on, in satoshis.</param>
/// <param name="IssuedAtHalving">The coins issued by all blocks before this halving, in satoshis.</param>
public sealed record Halving(int Number, long Height, DateOnly EstimatedDate, long SubsidyAfter, long IssuedAtHalving);

/// <summary>A snapshot of the Bitcoin issuance on one day. Heights and dates are estimates; see <see cref="BitcoinIssuance"/>.</summary>
/// <param name="Date">The day the snapshot is for.</param>
/// <param name="EstimatedHeight">The block height expected on that day.</param>
/// <param name="Subsidy">The block subsidy at that height, in satoshis.</param>
/// <param name="NextHalving">The next halving after that height.</param>
/// <param name="IssuedSupply">The coins issued up to that height, in satoshis.</param>
/// <param name="AnnualIssuance">The coins a year at the current subsidy and the target block interval, in satoshis.</param>
public sealed record IssuanceSnapshot(
    DateOnly Date,
    long EstimatedHeight,
    long Subsidy,
    Halving NextHalving,
    long IssuedSupply,
    long AnnualIssuance)
{
    /// <summary>Blocks left until the next halving, from the estimated height.</summary>
    public long BlocksToNextHalving => NextHalving.Height - EstimatedHeight;

    /// <summary>Coins not yet issued, in satoshis.</summary>
    public long RemainingSupply => BitcoinIssuance.TotalSupply - IssuedSupply;
}

/// <summary>
/// The Bitcoin issuance rules. The subsidy, the halving heights and the total supply are exact consequences of the
/// protocol: the subsidy starts at 50 BTC, halves every 210,000 blocks and is rounded down to whole satoshis. Dates
/// are estimates: they assume one block every 10 minutes from a reference block, and the real chain can be earlier or later.
/// </summary>
public static class BitcoinIssuance
{
    public const long SatoshisPerBitcoin = 100_000_000;

    /// <summary>The subsidy of the first 210,000 blocks, in satoshis.</summary>
    public const long InitialSubsidy = 50 * SatoshisPerBitcoin;

    public const int BlocksPerHalving = 210_000;

    /// <summary>The number of blocks a day at the target interval of 10 minutes.</summary>
    public const int BlocksPerDay = 144;

    /// <summary>After this many halvings the subsidy is zero.</summary>
    public const int MaxHalvings = 64;

    /// <summary>Block 840,000, the fourth halving, was mined on this day (UTC). It is the reference for the date estimates.</summary>
    public const long ReferenceHeight = 840_000;

    public static readonly DateOnly ReferenceDate = new(2024, 4, 20);

    /// <summary>The number of halvings that have taken effect at the given height.</summary>
    public static int HalvingsAt(long height) => (int)Math.Min(height / BlocksPerHalving, MaxHalvings);

    /// <summary>The block subsidy at the given height, in satoshis, rounded down as the protocol does.</summary>
    public static long Subsidy(long height)
    {
        var halvings = HalvingsAt(height);
        return halvings >= MaxHalvings ? 0 : InitialSubsidy >> halvings;
    }

    /// <summary>The first block height of the given halving.</summary>
    public static long HeightOfHalving(int number) => (long)number * BlocksPerHalving;

    /// <summary>The coins issued by the first <paramref name="blockCount"/> blocks (heights 0 to blockCount - 1), in satoshis.</summary>
    public static long IssuedAfter(long blockCount)
    {
        long total = 0;
        for (var halvings = 0; halvings < MaxHalvings; halvings++)
        {
            var start = (long)halvings * BlocksPerHalving;
            if (blockCount <= start)
            {
                break;
            }

            var blocks = Math.Min(blockCount - start, BlocksPerHalving);
            total += blocks * (InitialSubsidy >> halvings);
        }

        return total;
    }

    /// <summary>The total number of coins that will ever be issued, in satoshis: 2,099,999,997,690,000 with the rounding of the protocol.</summary>
    public static long TotalSupply => IssuedAfter(long.MaxValue);

    /// <summary>The block height expected on the given day, from the reference block and the target interval.</summary>
    public static long EstimatedHeight(DateOnly date) =>
        ReferenceHeight + (long)(date.DayNumber - ReferenceDate.DayNumber) * BlocksPerDay;

    /// <summary>The day a block at the given height is expected, from the reference block and the target interval.</summary>
    public static DateOnly EstimatedDate(long height) =>
        ReferenceDate.AddDays((int)Math.Floor((height - ReferenceHeight) / (double)BlocksPerDay));

    /// <summary>The halving that takes effect at the given height, with its expected date and the issuance up to it.</summary>
    public static Halving HalvingAt(int number)
    {
        var height = HeightOfHalving(number);
        return new Halving(number, height, EstimatedDate(height), Subsidy(height), IssuedAfter(height));
    }

    /// <summary>The snapshot of the issuance on the given day.</summary>
    public static IssuanceSnapshot SnapshotOn(DateOnly date)
    {
        var height = EstimatedHeight(date);
        var subsidy = Subsidy(height);
        var next = HalvingAt(Math.Min(HalvingsAt(height) + 1, MaxHalvings));
        return new IssuanceSnapshot(
            date,
            height,
            subsidy,
            next,
            IssuedAfter(height),
            subsidy * BlocksPerDay * 365);
    }

    /// <summary>The next <paramref name="count"/> halvings after the given day, in order. Fewer once the subsidy reaches zero.</summary>
    public static IReadOnlyList<Halving> Upcoming(DateOnly date, int count)
    {
        var first = HalvingsAt(EstimatedHeight(date)) + 1;
        var result = new List<Halving>();
        for (var number = first; number <= MaxHalvings && result.Count < count; number++)
        {
            result.Add(HalvingAt(number));
        }

        return result;
    }
}
