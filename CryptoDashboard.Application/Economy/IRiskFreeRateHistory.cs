using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Application.Economy;

/// <summary>Port: where the risk-free rate history comes from. The infrastructure layer decides how it is stored.</summary>
public interface IRiskFreeRateHistory
{
    /// <summary>The US Treasury yield of each maturity in <see cref="RiskFreeRateTenors.Years"/>, in that order. Empty when no data is available.</summary>
    IReadOnlyList<RiskFreeRateHistory> Benchmarks { get; }
}
