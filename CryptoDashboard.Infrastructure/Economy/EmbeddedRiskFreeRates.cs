using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Infrastructure.Economy;

/// <summary>
/// The US Treasury yield files embedded into this assembly at build time, one per maturity. The files are produced by
/// the CryptoUpdater console app from the FRED series DGS1, DGS5, DGS10 and DGS20. A maturity whose file is missing is left out.
/// </summary>
public sealed class EmbeddedRiskFreeRates : IRiskFreeRateHistory
{
    private readonly Lazy<IReadOnlyList<RiskFreeRateHistory>> _benchmarks;

    public EmbeddedRiskFreeRates()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the yield files.</param>
    public EmbeddedRiskFreeRates(Assembly resources)
    {
        _benchmarks = new Lazy<IReadOnlyList<RiskFreeRateHistory>>(() => Load(resources));
    }

    public IReadOnlyList<RiskFreeRateHistory> Benchmarks => _benchmarks.Value;

    /// <summary>The embedded resource name of the yield file of one maturity, as set in the project file.</summary>
    public static string FileName(int years) => $"USDYield{years}Y.txt.gz";

    private static IReadOnlyList<RiskFreeRateHistory> Load(Assembly assembly)
    {
        var benchmarks = new List<RiskFreeRateHistory>();
        foreach (var years in RiskFreeRateTenors.Years)
        {
            using var stream = assembly.GetManifestResourceStream(FileName(years));
            if (stream is null)
            {
                continue;
            }

            using var gzip = new GZipStream(stream, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip);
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
