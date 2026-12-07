using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.RiskFree;
using CryptoDashboard.Domain.RiskFree;
using CryptoDashboard.Infrastructure.Economy;

namespace CryptoDashboard.Infrastructure.RiskFree;

/// <summary>
/// The latest 10-year government bond yield of each country, from the FRED series the CryptoUpdater console app
/// writes into <c>Data/riskfree</c> and embeds at build time. A country whose file is missing is left out.
/// </summary>
public sealed class EmbeddedCountryRiskFreeRates : IRiskFreeRates
{
    private readonly Lazy<IReadOnlyList<CountryRiskFreeRate>> _latest;

    public EmbeddedCountryRiskFreeRates()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the yield files.</param>
    public EmbeddedCountryRiskFreeRates(Assembly resources)
    {
        _latest = new Lazy<IReadOnlyList<CountryRiskFreeRate>>(() => Load(resources));
    }

    public IReadOnlyList<CountryRiskFreeRate> Latest => _latest.Value;

    private static IReadOnlyList<CountryRiskFreeRate> Load(Assembly assembly)
    {
        var rates = new List<CountryRiskFreeRate>();
        foreach (var country in RiskFreeCountries.All)
        {
            using var stream = assembly.GetManifestResourceStream(country.FileName);
            if (stream is null)
            {
                continue;
            }

            using var gzip = new GZipStream(stream, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip);
            var latest = RiskFreeRateCsv.ReadPoints(reader).LastOrDefault();
            if (latest is null)
            {
                continue;
            }

            rates.Add(new CountryRiskFreeRate(country.Code, country.Name, latest.Date, latest.Yield));
        }

        return rates;
    }
}
