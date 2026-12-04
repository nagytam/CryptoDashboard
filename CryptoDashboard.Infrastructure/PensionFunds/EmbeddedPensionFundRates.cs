using CryptoDashboard.Application.PensionFunds;
using CryptoDashboard.Domain.PensionFunds;

namespace CryptoDashboard.Infrastructure.PensionFunds;

/// <summary>
/// The pension fund interest rates, compiled into the assembly. It is one list in <see cref="PensionFundRateData"/>,
/// returned for the Swiss pension funds source only.
/// </summary>
public sealed class EmbeddedPensionFundRates : IPensionFundRates
{
    private static readonly PensionFundRateList List = new(
        PensionFundRateSources.SwissPensionFunds.Name,
        PensionFundRateData.AsOf,
        PensionFundRateData.BvgMinimum,
        PensionFundRateData.Averages);

    public PensionFundRateList? For(string sourceName) =>
        string.Equals(sourceName, PensionFundRateSources.SwissPensionFunds.Name, StringComparison.Ordinal) ? List : null;
}
