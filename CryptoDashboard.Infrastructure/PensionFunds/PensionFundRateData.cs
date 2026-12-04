using CryptoDashboard.Domain.PensionFunds;

namespace CryptoDashboard.Infrastructure.PensionFunds;

/// <summary>
/// The pension fund interest rates, compiled into the assembly. The BVG minimum rates are the Federal Office of Social
/// Insurance's key figures for occupational pensions ("Wichtige Masszahlen im Bereich der beruflichen Vorsorge"), one
/// rate per year from 1985, where 2027 is the rate the Federal Council has set for that year. The average rates are the
/// 2025 figures of the Swisscanto pension fund study (published through Zürcher Kantonalbank) and of the Complementa
/// pension fund study, as reported in 2026, and the Swisscanto study's figures for 2022, 2023 and 2024 from the 2023,
/// 2024 and 2025 editions of that study. Averages before 2022 are not listed.
/// </summary>
internal static class PensionFundRateData
{
    /// <summary>The date this snapshot was compiled into the application. Update it whenever the entries change.</summary>
    public static readonly DateOnly AsOf = new(2026, 12, 4);

    public static readonly IReadOnlyList<BvgMinimumRate> BvgMinimum =
    [
        .. Years(1985, 2002, 4.00m),
        new(2003, 3.25m),
        new(2004, 2.25m),
        .. Years(2005, 2007, 2.50m),
        new(2008, 2.75m),
        .. Years(2009, 2011, 2.00m),
        .. Years(2012, 2013, 1.50m),
        .. Years(2014, 2015, 1.75m),
        new(2016, 1.25m),
        .. Years(2017, 2023, 1.00m),
        .. Years(2024, 2026, 1.25m),
        new(2027, 2.00m),
    ];

    public static readonly IReadOnlyList<PensionFundAverageRate> Averages =
    [
        new(2025, "Swisscanto Pensionskassenstudie", 4.6m, "After inflation", 528),
        new(2025, "Complementa Pensionskassenstudie", 4.3m, "Not stated", null),
        new(2024, "Swisscanto Pensionskassenstudie", 4.3m, "Not stated", null),
        new(2023, "Swisscanto Pensionskassenstudie", 2.44m, "Not stated", null),
        new(2022, "Swisscanto Pensionskassenstudie", 1.9m, "Not stated", null),
    ];

    private static IEnumerable<BvgMinimumRate> Years(int first, int last, decimal ratePercent) =>
        Enumerable.Range(first, last - first + 1).Select(year => new BvgMinimumRate(year, ratePercent));
}
