using CryptoDashboard.Domain.Banks;

namespace CryptoDashboard.Application.Banks;

/// <summary>Port: where the top banks and their crypto policy come from. The infrastructure layer decides how it is stored.</summary>
public interface IBankCryptoPolicies
{
    /// <summary>The list of the named bank crypto policy source, or null when no data is available for that source.</summary>
    BankCryptoPolicyList? For(string sourceName);
}
