using CryptoDashboard.Domain.Quantum;

namespace CryptoDashboard.Application.Quantum;

/// <summary>Port: the quantum readiness of each coin the dashboard follows, one row per coin, as the last update wrote it.</summary>
public interface IQuantumReadiness
{
    IReadOnlyList<CoinQuantumReadiness> Coins { get; }
}
