namespace CryptoDashboard.Application.Staking;

/// <summary>
/// One staking yield figure, in percent a year, with the date it describes and where it came from.
/// <see cref="YieldPercent"/> is the protocol reward before validator commission and fees, so that the coins are compared on one basis.
/// </summary>
public sealed record StakingYield(string Coin, string Ticker, decimal YieldPercent, DateOnly AsOf, string Source, string Note);

/// <summary>
/// Staking yields of the coins that can be staked. These are hand-maintained figures compiled from published sources,
/// not live data. Update them when a source changes materially, and set the date and source of each figure.
/// </summary>
public static class StakingYields
{
    /// <summary>A figure older than this many days is reported by <see cref="IsOutdated"/>.</summary>
    public const int MaxAgeDays = 90;

    public static readonly IReadOnlyList<StakingYield> All =
    [
        new(
            "Ethereum",
            "ETH",
            2.78m,
            new DateOnly(2026, 5, 31),
            "KuCoin blog, citing validator queue data from late May 2026 (the date is approximate)",
            "Other sources show about 2.5% for the base rate. Validators that run MEV-Boost can earn 0.5% to 1% more."),
        new(
            "Solana",
            "SOL",
            5.73m,
            new DateOnly(2026, 10, 24),
            "Streamflow, state of Solana staking; Staking Rewards shows 5.75%",
            "After a median validator commission of about 5% the yield is about 4.96%, according to CryptoTicker, 24 Oct 2026."),
    ];

    /// <summary>Whether the figure is older than <see cref="MaxAgeDays"/> on the given day.</summary>
    public static bool IsOutdated(StakingYield yield, DateOnly today) => today.DayNumber - yield.AsOf.DayNumber > MaxAgeDays;

    /// <summary>The staking yield minus a Treasury yield, in percentage points.</summary>
    public static decimal DifferenceToTreasury(StakingYield yield, decimal treasuryPercent) => yield.YieldPercent - treasuryPercent;
}
