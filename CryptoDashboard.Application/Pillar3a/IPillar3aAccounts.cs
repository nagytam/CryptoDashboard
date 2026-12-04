using CryptoDashboard.Domain.Pillar3a;

namespace CryptoDashboard.Application.Pillar3a;

/// <summary>Port: where the Säule 3a account rates come from. The infrastructure layer decides how they are stored.</summary>
public interface IPillar3aAccounts
{
    /// <summary>The account rates of the named source, or null when no data is available for that source.</summary>
    Pillar3aAccountRates? For(string sourceName);
}
