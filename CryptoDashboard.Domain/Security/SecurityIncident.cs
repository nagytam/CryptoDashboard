namespace CryptoDashboard.Domain.Security;

/// <summary>
/// A hack or exploit of a crypto protocol, exchange or bridge, from DefiLlama's list of hacks.
/// <see cref="AmountUsd"/> is the amount lost, in US dollars, as DefiLlama estimates it. <see cref="ReturnedUsd"/> is the part returned, when known.
/// </summary>
public sealed record SecurityIncident(
    DateOnly Date,
    string Name,
    string Classification,
    string Technique,
    decimal? AmountUsd,
    IReadOnlyList<string> Chains,
    decimal? ReturnedUsd);
