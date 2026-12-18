namespace CryptoDashboard.Domain.Quantum;

/// <summary>
/// How far a coin's network has got with protecting its signatures against a quantum computer, from the least to the most advanced.
/// A coin is at the stage its own developers have reached in public: a discussion is not a proposal, and a proposal is not a live upgrade.
/// </summary>
public enum QuantumStage
{
    /// <summary>No plan has been published that the updater could find.</summary>
    NoPublicPlan,

    /// <summary>The developers discuss the problem; no proposal has been written.</summary>
    Discussed,

    /// <summary>Research or a prototype; no upgrade is proposed for the network yet.</summary>
    Research,

    /// <summary>A written proposal or migration plan, not yet approved or activated.</summary>
    Proposed,

    /// <summary>The post-quantum signatures run on a test network.</summary>
    Testnet,

    /// <summary>The upgrade is approved and has a date on the main network.</summary>
    Scheduled,

    /// <summary>Post-quantum signatures run on the main network.</summary>
    Live,
}

/// <summary>
/// The quantum readiness of one coin, as the feed was last written. The problems, solutions and timeline are the updater's
/// assessment of the coin's public plans, with the sources it was taken from. The market figures are CoinGecko's, in US dollars.
/// </summary>
/// <param name="Date">The UTC day of the run that wrote the row.</param>
/// <param name="ReviewedOn">The day the assessment text was last reviewed.</param>
/// <param name="Symbol">The trading-pair symbol the dashboard follows, e.g. BTCUSDT.</param>
/// <param name="Name">The coin's name.</param>
/// <param name="Stage">The stage of the coin's post-quantum work.</param>
/// <param name="Signatures">The signature schemes that protect the coin today.</param>
/// <param name="Problems">What a quantum computer would put at risk on this network.</param>
/// <param name="Solutions">The proposed or running ways to protect it.</param>
/// <param name="Timeline">The dates the developers have named, and how firm they are.</param>
/// <param name="Sources">The web addresses the assessment was taken from.</param>
/// <param name="MarketCapUsd">The market capitalization in US dollars, or null when CoinGecko did not answer.</param>
/// <param name="MarketCapRank">The rank by market capitalization, or null when CoinGecko did not answer.</param>
public sealed record CoinQuantumReadiness(
    DateOnly Date,
    DateOnly ReviewedOn,
    string Symbol,
    string Name,
    QuantumStage Stage,
    string Signatures,
    IReadOnlyList<string> Problems,
    IReadOnlyList<string> Solutions,
    string Timeline,
    IReadOnlyList<string> Sources,
    decimal? MarketCapUsd,
    int? MarketCapRank)
{
    /// <summary>True when the coin has a written plan: a proposal or anything further along.</summary>
    public bool HasPlan => Stage >= QuantumStage.Proposed;
}

/// <summary>The figures of the coins that the page shows.</summary>
public static class QuantumReadinessMetrics
{
    /// <summary>The coins by market capitalization rank, a coin without a rank last (ties by name).</summary>
    public static IReadOnlyList<CoinQuantumReadiness> Ranked(IEnumerable<CoinQuantumReadiness> coins) =>
        coins.OrderBy(coin => coin.MarketCapRank ?? int.MaxValue)
            .ThenBy(coin => coin.Name, StringComparer.Ordinal)
            .ToList();

    /// <summary>The market value of the coins with a written plan, as a share of the market value of all coins that have a figure. Null without figures.</summary>
    public static decimal? ShareOfMarketWithPlan(IEnumerable<CoinQuantumReadiness> coins)
    {
        var valued = coins.Where(coin => coin.MarketCapUsd is > 0m).ToList();
        var total = valued.Sum(coin => coin.MarketCapUsd!.Value);
        if (total <= 0m)
        {
            return null;
        }

        var withPlan = valued.Where(coin => coin.HasPlan).Sum(coin => coin.MarketCapUsd!.Value);
        return withPlan / total * 100m;
    }
}
