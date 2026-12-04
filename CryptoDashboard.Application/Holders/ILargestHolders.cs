using CryptoDashboard.Domain.Holders;

namespace CryptoDashboard.Application.Holders;

/// <summary>Port: where the largest holder data comes from. The infrastructure layer decides how it is stored.</summary>
public interface ILargestHolders
{
    /// <summary>The largest holder of each coin that has one, in the order of the stored file. Empty when no data is available.</summary>
    IReadOnlyList<LargestHolder> Holders { get; }
}
