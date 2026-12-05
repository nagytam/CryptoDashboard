namespace CryptoDashboard.Domain.Supply;

/// <summary>
/// One coin's supply on one day, in coins, from CoinGecko. <see cref="Max"/> is null for a coin without a fixed cap.
/// </summary>
public sealed record CoinSupplyDay(DateOnly Date, string Symbol, decimal? Circulating, decimal? Total, decimal? Max)
{
    /// <summary>The share of the fixed cap that is already in circulation, or null when the coin has no cap.</summary>
    public decimal? PercentOfMax => Max is > 0m && Circulating is { } circulating ? circulating / Max.Value * 100m : null;
}

/// <summary>How new coins come into existence, as the protocol is designed. This is a description, not a live rate.</summary>
/// <param name="Symbol">The trading-pair symbol, e.g. BTCUSDT.</param>
/// <param name="Model">A short name for the supply model, e.g. "Capped".</param>
/// <param name="Description">What the protocol does with new coins.</param>
public sealed record IssuanceRule(string Symbol, string Model, string Description);

public static class IssuanceRules
{
    /// <summary>The date the descriptions were last checked against the protocols' published documentation.</summary>
    public static readonly DateOnly AsOf = new(2026, 12, 5);

    public static readonly IReadOnlyList<IssuanceRule> All =
    [
        new("BTCUSDT", "Capped", "A fixed cap of 21 million coins. The block reward halves about every four years (every 210,000 blocks)."),
        new("BCHUSDT", "Capped", "A fixed cap of 21 million coins, with the same halving schedule as Bitcoin."),
        new("ETHUSDT", "Inflation, with burn", "No fixed cap. New ETH is paid to validators, and the base fee of each transaction is burned, so the supply can shrink in busy periods."),
        new("XRPUSDT", "Fixed supply", "All 100 billion XRP were created at launch. No new XRP is issued, and the transaction fee is destroyed."),
        new("SOLUSDT", "Inflation, falling", "No fixed cap. New SOL is paid to validators. The protocol lowers the inflation rate each year towards a long-term floor."),
        new("ADAUSDT", "Capped", "A fixed cap of 45 billion ADA. New ADA comes from the reserve as rewards, until the cap is reached."),
        new("DOGEUSDT", "Inflation, fixed reward", "No fixed cap. Each block pays a fixed reward, so the supply grows by about the same amount each year and the inflation rate falls."),
        new("DOTUSDT", "Inflation, targeted", "No fixed cap. The protocol aims at a yearly inflation rate of about 10%, adjusted by how much DOT is staked."),
        new("LTCUSDT", "Capped", "A fixed cap of 84 million coins. The block reward halves about every four years (every 840,000 blocks)."),
        new("TRXUSDT", "Inflation, by governance", "No fixed cap. New TRX is paid as block and staking rewards, and the rate is set by the network's governance."),
    ];
}
