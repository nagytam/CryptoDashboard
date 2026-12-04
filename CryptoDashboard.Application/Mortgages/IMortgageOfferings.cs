using CryptoDashboard.Domain.Mortgages;

namespace CryptoDashboard.Application.Mortgages;

/// <summary>Port: where the mortgage rates come from. The infrastructure layer decides how they are stored.</summary>
public interface IMortgageOfferings
{
    /// <summary>The mortgage offerings of the named source, or null when no data is available for that source.</summary>
    MortgageOfferings? For(string sourceName);
}
