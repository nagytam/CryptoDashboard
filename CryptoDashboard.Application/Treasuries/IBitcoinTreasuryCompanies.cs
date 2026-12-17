using CryptoDashboard.Domain.Treasuries;

namespace CryptoDashboard.Application.Treasuries;

/// <summary>Port: the companies that hold bitcoin, one row per company and day, oldest first.</summary>
public interface IBitcoinTreasuryCompanies
{
    IReadOnlyList<BitcoinTreasuryCompanyDay> History { get; }
}
