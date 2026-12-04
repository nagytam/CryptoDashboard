namespace CryptoDashboard.Domain.Mortgages;

/// <summary>The fixed-rate terms of a mortgage, in years, that the comparison lists.</summary>
public static class MortgageTerms
{
    /// <summary>The fixed-rate terms in years, from 1 to 15.</summary>
    public static readonly IReadOnlyList<int> FixedYears = Enumerable.Range(1, 15).ToList();
}

/// <summary>
/// One mortgage provider's interest rates, in percent per year: the fixed rate for each term it offers, keyed by the
/// term in years, and its variable rate. A term the provider does not offer has no entry.
/// </summary>
public sealed record MortgageOffer(string Provider, IReadOnlyDictionary<int, decimal> FixedRatesPercent, decimal? VariableRatePercent);

/// <summary>
/// The mortgage offerings of one source on one day: the rates each provider offers, as the comparison showed them on that day.
/// </summary>
public sealed record MortgageOfferings(string Source, DateOnly AsOf, IReadOnlyList<MortgageOffer> Offers);
