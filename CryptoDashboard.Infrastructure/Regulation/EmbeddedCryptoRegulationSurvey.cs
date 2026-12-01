using CryptoDashboard.Application.Regulation;
using CryptoDashboard.Domain.Regulation;

namespace CryptoDashboard.Infrastructure.Regulation;

/// <summary>
/// The crypto regulation survey, compiled into the assembly. It is one list in <see cref="CryptoRegulationData"/>,
/// returned for the survey source only.
/// </summary>
public sealed class EmbeddedCryptoRegulationSurvey : ICryptoRegulationSurvey
{
    private static readonly RegulationSurvey Survey = new(RegulationSources.Survey.Name, CryptoRegulationData.AsOf, CryptoRegulationData.Countries);

    public RegulationSurvey? For(string sourceName) =>
        string.Equals(sourceName, RegulationSources.Survey.Name, StringComparison.Ordinal) ? Survey : null;
}
