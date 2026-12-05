using CryptoDashboard.Domain.Derivatives;

namespace CryptoDashboard.Application.Derivatives;

/// <summary>Port: the daily funding, open interest and long/short figures of each perpetual-futures market, oldest first.</summary>
public interface IDerivatives
{
    IReadOnlyList<DerivativesDay> History { get; }
}
