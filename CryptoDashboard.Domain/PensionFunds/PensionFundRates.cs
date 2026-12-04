namespace CryptoDashboard.Domain.PensionFunds;

/// <summary>
/// The minimum interest rate the law requires on the retirement assets (Altersguthaben) of the occupational pension
/// plans (BVG / LPP) for one year, in percent per year. The Federal Council sets it each year.
/// </summary>
public sealed record BvgMinimumRate(int Year, decimal RatePercent);

/// <summary>
/// The average interest rate the Swiss pension funds credited to the retirement assets of their insured persons in one
/// year, from one study. <see cref="Basis"/> says whether the rate is after inflation or is not stated, and
/// <see cref="FundCount"/> is the number of funds in the study, or null when the study does not say.
/// </summary>
public sealed record PensionFundAverageRate(
    int Year,
    string Study,
    decimal RatePercent,
    string Basis,
    int? FundCount);

/// <summary>
/// The pension fund interest rates of one named source. <see cref="BvgMinimum"/> is ordered by year, from the first
/// year to the last one published. <see cref="Averages"/> lists the studies, newest first. <see cref="AsOf"/> is the
/// date the snapshot was compiled.
/// </summary>
public sealed record PensionFundRateList(
    string SourceName,
    DateOnly AsOf,
    IReadOnlyList<BvgMinimumRate> BvgMinimum,
    IReadOnlyList<PensionFundAverageRate> Averages);

/// <summary>Where the pension fund interest rates come from. The name is the key the settings store.</summary>
public sealed record PensionFundRateSource(string Name, string Url);

/// <summary>The pension fund interest rate sources the application knows about.</summary>
public static class PensionFundRateSources
{
    /// <summary>
    /// The list the pension funds page shows. The BVG minimum rates are the Federal Office of Social Insurance's
    /// table of key figures for occupational pensions. The average rates are from the Swisscanto and Complementa
    /// pension fund studies, as reported.
    /// </summary>
    public static readonly PensionFundRateSource SwissPensionFunds = new(
        "BVG minimum and pension fund rates",
        "https://www.bsv.admin.ch/dam/de/sd-web/3jZGqTLgADbl/BPP_Zahlen_85_2026.pdf");

    public static readonly IReadOnlyList<PensionFundRateSource> All = [SwissPensionFunds];
}
