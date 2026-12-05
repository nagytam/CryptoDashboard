using CryptoDashboard.Domain.Solana;

namespace CryptoDashboard.Application.Solana;

/// <summary>Port: the daily figures of the Solana network, oldest first.</summary>
public interface ISolanaNetwork
{
    IReadOnlyList<SolanaDay> History { get; }
}
