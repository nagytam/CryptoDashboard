using CryptoDashboard.Domain.RiskFree;

namespace CryptoDashboard.Infrastructure.RiskFree;

/// <summary>
/// The latest 10-year government bond yield of each country, compiled into the assembly. The figures are the
/// long-term government bond yield series of the OECD as published by the Federal Reserve Bank of St. Louis (FRED),
/// series IRLTLT01&lt;country&gt;M156N, latest monthly observation 2026-10-01. Countries whose series have no recent
/// observation (Iceland, Russia) and countries without a series are left out. Regenerate rather than edit by hand.
/// </summary>
internal static class RiskFreeRateData
{
    /// <summary>The date of the observations in this snapshot. Update it whenever the figures change.</summary>
    public static readonly DateOnly AsOf = new(2026, 10, 1);

    public static readonly IReadOnlyList<CountryRiskFreeRate> Countries =
    [
        new("AUS", "Australia", AsOf, 5.27m),
        new("AUT", "Austria", AsOf, 3.69m),
        new("BEL", "Belgium", AsOf, 4.38m),
        new("CAN", "Canada", AsOf, 3.87m),
        new("CHE", "Switzerland", AsOf, 0.51m),
        new("CHL", "Chile", AsOf, 6.05m),
        new("CZE", "Czechia", AsOf, 5.37m),
        new("DEU", "Germany", AsOf, 3.42m),
        new("DNK", "Denmark", AsOf, 3.23m),
        new("ESP", "Spain", AsOf, 4.07m),
        new("FIN", "Finland", AsOf, 3.82m),
        new("FRA", "France", AsOf, 4.89m),
        new("GBR", "United Kingdom", AsOf, 5.34m),
        new("GRC", "Greece", AsOf, 4.41m),
        new("HUN", "Hungary", AsOf, 5.57m),
        new("IRL", "Ireland", AsOf, 3.55m),
        new("ISR", "Israel", AsOf, 4.25m),
        new("ITA", "Italy", AsOf, 4.68m),
        new("JPN", "Japan", AsOf, 2.76m),
        new("KOR", "South Korea", AsOf, 4.21m),
        new("LUX", "Luxembourg", AsOf, 3.70m),
        new("MEX", "Mexico", AsOf, 9.25m),
        new("NLD", "Netherlands", AsOf, 3.54m),
        new("NOR", "Norway", AsOf, 4.43m),
        new("NZL", "New Zealand", AsOf, 5.01m),
        new("POL", "Poland", AsOf, 6.32m),
        new("PRT", "Portugal", AsOf, 3.92m),
        new("SVK", "Slovakia", AsOf, 4.31m),
        new("SVN", "Slovenia", AsOf, 3.99m),
        new("SWE", "Sweden", AsOf, 3.17m),
        new("USA", "United States", AsOf, 5.13m),
        new("ZAF", "South Africa", AsOf, 8.94m),
    ];
}
