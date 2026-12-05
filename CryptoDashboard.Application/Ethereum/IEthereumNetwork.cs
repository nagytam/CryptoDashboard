using CryptoDashboard.Domain.Ethereum;

namespace CryptoDashboard.Application.Ethereum;

/// <summary>Port: the daily figures of the Ethereum network, oldest first. The infrastructure layer decides where they come from.</summary>
public interface IEthereumNetwork
{
    IReadOnlyList<EthereumDay> History { get; }
}
