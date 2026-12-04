using CryptoDashboard.Domain.RiskFree;

namespace CryptoDashboard.Application.RiskFree;

/// <summary>Port: the latest risk-free rate of each country. The infrastructure layer decides where the figures come from.</summary>
public interface IRiskFreeRates
{
    /// <summary>One entry per country with a recent observation, in code order.</summary>
    IReadOnlyList<CountryRiskFreeRate> Latest { get; }
}
