using CryptoDashboard.Domain.Derivatives;

namespace CryptoDashboard.Application.Derivatives;

/// <summary>Port: the daily top-trader and taker-volume ratios of each perpetual-futures market, oldest first.</summary>
public interface IDerivativeRatios
{
    IReadOnlyList<DerivativeRatioDay> History { get; }
}
