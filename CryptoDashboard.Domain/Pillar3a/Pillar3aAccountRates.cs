namespace CryptoDashboard.Domain.Pillar3a;

/// <summary>
/// The Säule 3a account offerings of one source on one day: the rate each provider's account pays, in percent per year.
/// </summary>
public sealed record Pillar3aAccountRates(string Source, DateOnly AsOf, IReadOnlyList<Pillar3aAccountOffer> Offers);
