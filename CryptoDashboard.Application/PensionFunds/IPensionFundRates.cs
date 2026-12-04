using CryptoDashboard.Domain.PensionFunds;

namespace CryptoDashboard.Application.PensionFunds;

/// <summary>Port: where the pension fund interest rates come from. The infrastructure layer decides how they are stored.</summary>
public interface IPensionFundRates
{
    /// <summary>The rates of the named source, or null when no data is available for that source.</summary>
    PensionFundRateList? For(string sourceName);
}
