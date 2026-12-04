using CryptoDashboard.Domain.Network;

namespace CryptoDashboard.Application.BitcoinNetwork;

/// <summary>Port: the daily figures of the Bitcoin network, oldest first. The infrastructure layer decides where they come from.</summary>
public interface IBitcoinNetwork
{
    IReadOnlyList<BitcoinNetworkDay> History { get; }
}
