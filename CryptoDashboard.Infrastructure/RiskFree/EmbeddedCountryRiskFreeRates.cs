using CryptoDashboard.Application.RiskFree;
using CryptoDashboard.Domain.RiskFree;
using CryptoDashboard.Infrastructure.Economy;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.RiskFree;

/// <summary>
/// The latest 10-year government bond yield of each country, from the FRED series the CryptoUpdater console app
/// writes into <c>Data/riskfree</c> and embeds at build time. A country whose file is missing is left out.
/// </summary>
public sealed class EmbeddedCountryRiskFreeRates : IRiskFreeRates
{
    private readonly Lazy<IReadOnlyList<CountryRiskFreeRate>> _latest;

    public EmbeddedCountryRiskFreeRates()
    {
        _latest = new Lazy<IReadOnlyList<CountryRiskFreeRate>>(() => Load());
    }

    public IReadOnlyList<CountryRiskFreeRate> Latest => _latest.Value;

    private static IReadOnlyList<CountryRiskFreeRate> Load()
    {
        var rates = new List<CountryRiskFreeRate>();
        foreach (var country in RiskFreeCountries.All)
        {
            using var reader = DataFeedStore.OpenText(country.FileName);
            if (reader is null)
            {
                continue;
            }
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
