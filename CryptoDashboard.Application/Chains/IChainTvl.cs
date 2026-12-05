using CryptoDashboard.Domain.Chains;

namespace CryptoDashboard.Application.Chains;

/// <summary>Port: the daily value locked in DeFi on each tracked blockchain, oldest first.</summary>
public interface IChainTvl
{
    IReadOnlyList<ChainTvlDay> History { get; }
}
