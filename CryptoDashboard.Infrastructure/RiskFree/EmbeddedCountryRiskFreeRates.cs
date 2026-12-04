using CryptoDashboard.Application.RiskFree;
using CryptoDashboard.Domain.RiskFree;

namespace CryptoDashboard.Infrastructure.RiskFree;

/// <summary>The risk-free rates, compiled into the assembly from <see cref="RiskFreeRateData"/>.</summary>
public sealed class EmbeddedCountryRiskFreeRates : IRiskFreeRates
{
    public IReadOnlyList<CountryRiskFreeRate> Latest => RiskFreeRateData.Countries;
}
