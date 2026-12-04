using CryptoDashboard.Application.Banks;
using CryptoDashboard.Domain.Banks;

namespace CryptoDashboard.Infrastructure.Banks;

/// <summary>
/// The top bank crypto policy list, compiled into the assembly. It is one list in <see cref="BankCryptoPolicyData"/>,
/// returned for the top banks source only.
/// </summary>
public sealed class EmbeddedBankCryptoPolicies : IBankCryptoPolicies
{
    private static readonly BankCryptoPolicyList List = new(
        BankCryptoPolicySources.TopBanks.Name,
        BankCryptoPolicyData.AsOf,
        BankCryptoPolicyData.Banks);

    public BankCryptoPolicyList? For(string sourceName) =>
        string.Equals(sourceName, BankCryptoPolicySources.TopBanks.Name, StringComparison.Ordinal) ? List : null;
}
