namespace CryptoDashboard.Domain.RiskFree;

/// <summary>
/// A country whose 10-year government bond yield the risk-free rate page shows. <see cref="Code"/> is the ISO 3166-1
/// alpha-3 code the world map draws by; <see cref="FredCode"/> is the alpha-2 code of the OECD long-term government bond
/// yield series at the Federal Reserve Bank of St. Louis (FRED), IRLTLT01&lt;FredCode&gt;M156N.
/// </summary>
public sealed record RiskFreeCountry(string Code, string FredCode, string Name)
{
    /// <summary>The FRED series id of the country's monthly 10-year yield, in percent per year.</summary>
    public string SeriesId => $"IRLTLT01{FredCode}M156N";

    /// <summary>The file the updater writes the series to, relative to the data directory, and the embedded resource name.</summary>
    public string FileName => $"riskfree/{Code}.txt.gz";
}

public static class RiskFreeCountries
{
    /// <summary>
    /// The countries with a series in FRED. Iceland and Russia have no recent observation and are left out. The
    /// updater downloads each series into <see cref="RiskFreeCountry.FileName"/>; the page reads those files.
    /// </summary>
    public static readonly IReadOnlyList<RiskFreeCountry> All =
    [
        new("AUS", "AU", "Australia"),
        new("AUT", "AT", "Austria"),
        new("BEL", "BE", "Belgium"),
        new("CAN", "CA", "Canada"),
        new("CHE", "CH", "Switzerland"),
        new("CHL", "CL", "Chile"),
        new("CZE", "CZ", "Czechia"),
        new("DEU", "DE", "Germany"),
        new("DNK", "DK", "Denmark"),
        new("ESP", "ES", "Spain"),
        new("FIN", "FI", "Finland"),
        new("FRA", "FR", "France"),
        new("GBR", "GB", "United Kingdom"),
        new("GRC", "GR", "Greece"),
        new("HUN", "HU", "Hungary"),
        new("IRL", "IE", "Ireland"),
        new("ISR", "IL", "Israel"),
        new("ITA", "IT", "Italy"),
        new("JPN", "JP", "Japan"),
        new("KOR", "KR", "South Korea"),
        new("LUX", "LU", "Luxembourg"),
        new("MEX", "MX", "Mexico"),
        new("NLD", "NL", "Netherlands"),
        new("NOR", "NO", "Norway"),
        new("NZL", "NZ", "New Zealand"),
        new("POL", "PL", "Poland"),
        new("PRT", "PT", "Portugal"),
        new("SVK", "SK", "Slovakia"),
        new("SVN", "SI", "Slovenia"),
        new("SWE", "SE", "Sweden"),
        new("USA", "US", "United States"),
        new("ZAF", "ZA", "South Africa"),
    ];
}
