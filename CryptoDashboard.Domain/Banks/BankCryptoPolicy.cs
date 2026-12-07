namespace CryptoDashboard.Domain.Banks;

/// <summary>
/// What a bank offers in crypto assets, from the most active to the most limited. The order is the legend order.
/// </summary>
public enum BankCryptoStance
{
    /// <summary>The bank offers crypto trading or custody to its clients, retail or institutional, in a licensed form.</summary>
    Active,

    /// <summary>Only part of a crypto offer: ETF or fund access, advisory, a planned service, or a loan or payment route.</summary>
    Limited,

    /// <summary>Pilots, stablecoin or tokenisation projects, or a joint venture, with no crypto service for clients yet.</summary>
    Exploring,

    /// <summary>The rules of the country, or the bank's own policy, bar or heavily restrict crypto services.</summary>
    Restricted,

    /// <summary>No reliable public source was found for the bank's crypto policy when the list was compiled.</summary>
    NotVerified,
}

/// <summary>
/// One bank of the list. <see cref="Rank"/> is the place by total assets, or null for a bank outside the top 100, <see cref="Code"/> the ISO 3166-1
/// alpha-3 code of the bank's home country, and <see cref="Summary"/> a short English description of its policy.
/// </summary>
public sealed record BankCryptoPolicy(
    int? Rank,
    string Name,
    string Code,
    string Country,
    decimal TotalAssetsUsdBn,
    BankCryptoStance Stance,
    string Summary);

/// <summary>
/// A list of the largest banks and their crypto policy, from one named source. <see cref="Banks"/> is ordered by
/// <see cref="BankCryptoPolicy.Rank"/>. <see cref="AsOf"/> is the date the snapshot was compiled.
/// </summary>
public sealed record BankCryptoPolicyList(string SourceName, DateOnly AsOf, IReadOnlyList<BankCryptoPolicy> Banks);

/// <summary>Where a bank crypto policy list comes from. The name is the key the settings store.</summary>
public sealed record BankCryptoPolicySource(string Name, string Url);

/// <summary>The bank crypto policy sources the application knows about.</summary>
public static class BankCryptoPolicySources
{
    /// <summary>
    /// The list the compliance page shows. The ranking is S&amp;P Global Market Intelligence's ranking of the largest
    /// banks by total assets, as reported. The policies are compiled from public reporting and the banks' own
    /// announcements.
    /// </summary>
    public static readonly BankCryptoPolicySource TopBanks = new(
        "Top 100 banks crypto policy",
        "https://www.spglobal.com/market-intelligence/en/news-insights/topics/worlds-largest-banks");

    public static readonly IReadOnlyList<BankCryptoPolicySource> All = [TopBanks];
}
