namespace CryptoDashboard.Domain.Regulation;

/// <summary>
/// How a country treats crypto assets. Ordered from the most open to the most closed, so a legend can list them
/// in one sequence.
/// </summary>
public enum RegulationStatus
{
    /// <summary>Legal, with a licensing or registration regime for the businesses that deal in crypto assets.</summary>
    Regulated,

    /// <summary>Legal to hold and trade, but without a specific crypto framework, or with rules still forming.</summary>
    Unregulated,

    /// <summary>Legal to hold, but trading, banking or some services are limited, or the rules are partial.</summary>
    Restricted,

    /// <summary>Trading, mining or use of crypto assets is banned.</summary>
    Prohibited,
}

/// <summary>One country's crypto rules. <see cref="Hint"/> is a short English summary shown next to the status.</summary>
public sealed record CountryRegulation(string Code, string Name, RegulationStatus Status, string Hint);

/// <summary>
/// A survey of the crypto rules of many countries, from one named source. <see cref="Countries"/> holds one entry
/// per country, keyed by its ISO 3166-1 alpha-3 code. <see cref="AsOf"/> is the date the snapshot was compiled.
/// </summary>
public sealed record RegulationSurvey(string SourceName, DateOnly AsOf, IReadOnlyList<CountryRegulation> Countries);

/// <summary>Where a regulation survey comes from. The name is the key the settings store.</summary>
public sealed record RegulationSource(string Name, string Url);

/// <summary>The crypto regulation sources the application knows about.</summary>
public static class RegulationSources
{
    /// <summary>
    /// The survey the regulation map shows. The per-country summaries are compiled from public sources, and the Law
    /// Library of Congress world survey "Regulation of Cryptocurrency Around the World" is the reference.
    /// </summary>
    public static readonly RegulationSource Survey = new(
        "Crypto regulation survey",
        "https://www.loc.gov/law/help/cryptocurrency/world-survey.php");

    public static readonly IReadOnlyList<RegulationSource> All = [Survey];
}
