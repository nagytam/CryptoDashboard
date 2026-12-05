namespace CryptoDashboard.Domain.Stablecoins;

/// <summary>The total market value of the stablecoins that DefiLlama tracks, on one day, in US dollars.</summary>
public sealed record StablecoinDay(DateOnly Date, decimal TotalUsd);

/// <summary>One stablecoin at the time of a run: its circulating value in US dollars and its price.</summary>
/// <param name="Price">The price in US dollars. A stablecoin is pegged to 1, so the deviation is the price minus 1.</param>
public sealed record StablecoinSnapshot(DateOnly Date, string Symbol, string Name, decimal? CirculatingUsd, decimal? Price)
{
    /// <summary>How far the price is from the peg, as a fraction (0.001 is 0.1% above the peg).</summary>
    public decimal? PegDeviation => Price is { } price ? price - 1m : null;
}
