using CryptoDashboard.Domain.Institutions;

namespace CryptoDashboard.Application.Institutions;

/// <summary>Port: the institutional holdings of each coin. The infrastructure layer decides how they are stored.</summary>
public interface IInstitutionalHolders
{
    /// <summary>The holdings, largest first within each coin. Empty when none are embedded.</summary>
    IReadOnlyList<InstitutionalHolder> Holders { get; }
}
