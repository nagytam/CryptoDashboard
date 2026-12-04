namespace CryptoDashboard.Domain.Tax;

/// <summary>How the tax rules of a country treat a private investor's crypto gains, in one word, for the map.</summary>
public enum CryptoTaxTreatment
{
    /// <summary>Gains from selling or swapping are taxed as income or as a capital gain, without a general exemption.</summary>
    Taxed,

    /// <summary>Taxed only in some cases, such as a short holding period, a trading business or a yearly allowance above the limit.</summary>
    Conditional,

    /// <summary>Gains of a private investor are generally not taxed; other income from crypto (staking, mining, business) may be.</summary>
    Exempt,

    /// <summary>The rules are unsettled or the market is closed to exchanges, so no reliable summary is given.</summary>
    Unclear,
}

/// <summary>
/// The crypto tax summary of one country for a private investor. The texts are short and general and do not replace
/// professional advice. <see cref="SourceUrl"/> names the official source the summary should be checked against.
/// </summary>
/// <param name="CountryCode">The ISO 3166-1 alpha-3 code, as used by the map.</param>
public sealed record CryptoTaxRule(
    string CountryCode,
    string CountryName,
    CryptoTaxTreatment Treatment,
    string Gains,
    string Holding,
    string IncomeFromRewards,
    string WealthTax,
    string SourceName,
    string SourceUrl);
