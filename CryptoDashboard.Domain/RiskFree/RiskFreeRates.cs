namespace CryptoDashboard.Domain.RiskFree;

/// <summary>
/// One country's risk-free rate: the yield of its 10-year government bond, as a percentage per year, with the date
/// of the observation it comes from. <see cref="Code"/> is the ISO 3166-1 alpha-3 code the world map draws by.
/// </summary>
public sealed record CountryRiskFreeRate(string Code, string Name, DateOnly Date, decimal YieldPercent);
