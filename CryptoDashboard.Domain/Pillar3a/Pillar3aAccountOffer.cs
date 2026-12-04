namespace CryptoDashboard.Domain.Pillar3a;

/// <summary>
/// One Säule 3a account offering: the provider and the interest rate its account pays, as a percentage per year.
/// The rate is the one shown for the account at the date of the snapshot the offering comes from.
/// </summary>
public sealed record Pillar3aAccountOffer(string Provider, decimal RatePercent);
