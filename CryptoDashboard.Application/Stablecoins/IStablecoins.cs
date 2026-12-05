using CryptoDashboard.Domain.Stablecoins;

namespace CryptoDashboard.Application.Stablecoins;

/// <summary>Port: the total value of the stablecoins by day, and the largest stablecoins at each run, oldest first.</summary>
public interface IStablecoins
{
    IReadOnlyList<StablecoinDay> TotalHistory { get; }

    IReadOnlyList<StablecoinSnapshot> Largest { get; }
}
