using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Economy;

/// <summary>
/// The US Treasury yield files embedded into this assembly at build time, one per maturity. The files are produced by
/// the CryptoUpdater console app from the FRED series DGS1, DGS5, DGS10 and DGS20. A maturity whose file is missing is left out.
/// </summary>
public sealed class EmbeddedRiskFreeRates : IRiskFreeRateHistory
{
    private readonly Lazy<IReadOnlyList<RiskFreeRateHistory>> _benchmarks;

    public EmbeddedRiskFreeRates()
    {
        _benchmarks = new Lazy<IReadOnlyList<RiskFreeRateHistory>>(() => Load());
    }

    public IReadOnlyList<RiskFreeRateHistory> Benchmarks => _benchmarks.Value;

    /// <summary>The embedded resource name of the yield file of one maturity, as set in the project file.</summary>
    public static string FileName(int years) => $"USDYield{years}Y.txt.gz";

    private static IReadOnlyList<RiskFreeRateHistory> Load()
    {
        var benchmarks = new List<RiskFreeRateHistory>();
        foreach (var years in RiskFreeRateTenors.Years)
        {
            using var reader = DataFeedStore.OpenText(FileName(years));
            if (reader is null)
            {
                continue;
            }
            // FRED series DGS1, DGS5, DGS10 and DGS20: the US Treasury's constant maturity yields, in percent per year.
            benchmarks.Add(new RiskFreeRateHistory(
                years,
                $"DGS{years}",
                $"US Treasury {years}-year yield",
                "percent per year",
                RiskFreeRateCsv.ReadPoints(reader)));
        }

        return benchmarks;
    }
}
