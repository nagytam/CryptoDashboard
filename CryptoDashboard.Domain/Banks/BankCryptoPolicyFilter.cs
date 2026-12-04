using System.Globalization;

namespace CryptoDashboard.Domain.Banks;

/// <summary>The filters of the top banks table: the crypto stance and the home country.</summary>
public static class BankCryptoPolicyFilter
{
    /// <summary>The banks that match both filters. A null filter matches every bank.</summary>
    /// <param name="banks">The banks to filter, in their rank order.</param>
    /// <param name="stance">The crypto stance to show, or null for all stances.</param>
    /// <param name="countryCode">The ISO 3166-1 alpha-3 code of the home country to show, or null for all countries.</param>
    public static IEnumerable<BankCryptoPolicy> Apply(IEnumerable<BankCryptoPolicy> banks, BankCryptoStance? stance, string? countryCode) =>
        banks.Where(bank => stance is null || bank.Stance == stance)
            .Where(bank => countryCode is null || bank.Code == countryCode);

    /// <summary>The home countries of the banks, one entry each, ordered by the country name.</summary>
    public static IReadOnlyList<(string Code, string Country)> Countries(IEnumerable<BankCryptoPolicy> banks) =>
        banks.GroupBy(bank => bank.Code, StringComparer.Ordinal)
            .Select(group => (group.Key, group.First().Country))
            .OrderBy(country => country.Item2, StringComparer.Create(CultureInfo.InvariantCulture, false))
            .ToList();
}
