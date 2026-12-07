using CryptoDashboard.Domain.Mortgages;

namespace CryptoDashboard.Application.Mortgages;

/// <summary>Port: where the SARON mortgage rates come from. The infrastructure layer decides how they are stored.</summary>
public interface ISaronMortgageOfferings
{
    /// <summary>The SARON mortgage offers of the named source, or null when no data is available for that source.</summary>
    SaronMortgageOfferings? For(string sourceName);
}
