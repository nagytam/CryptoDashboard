namespace CryptoDashboard.Domain.Mortgages;

/// <summary>
/// One SARON mortgage offer of a provider: the rate in percent per year, for a product of the provider. The SARON rate
/// follows the Swiss Average Rate Overnight, so it is a variable rate, separate from the fixed and variable rates of
/// <see cref="MortgageOffer"/>.
/// </summary>
public sealed record SaronMortgageOffer(string Provider, string Product, decimal RatePercent);

/// <summary>The SARON mortgage offers of one source on one day, as the source listed them on that day.</summary>
public sealed record SaronMortgageOfferings(string Source, DateOnly AsOf, IReadOnlyList<SaronMortgageOffer> Offers);
