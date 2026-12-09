using CryptoDashboard.Domain.Mining;

namespace CryptoDashboard.Application.Mining;

/// <summary>Port: the daily snapshots of the Bitcoin difficulty adjustment in progress, oldest first. The infrastructure layer decides where they come from.</summary>
public interface IDifficultyAdjustments
{
    IReadOnlyList<DifficultyAdjustmentDay> History { get; }
}
