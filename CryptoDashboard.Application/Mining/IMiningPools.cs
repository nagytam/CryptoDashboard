using CryptoDashboard.Domain.Mining;

namespace CryptoDashboard.Application.Mining;

/// <summary>Port: the daily snapshots of the blocks each mining pool found in the week before, oldest first. The infrastructure layer decides where they come from.</summary>
public interface IMiningPools
{
    IReadOnlyList<MiningPoolDay> History { get; }
}
