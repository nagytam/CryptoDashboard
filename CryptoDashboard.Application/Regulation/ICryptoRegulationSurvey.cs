using CryptoDashboard.Domain.Regulation;

namespace CryptoDashboard.Application.Regulation;

/// <summary>Port: where the crypto regulation survey comes from. The infrastructure layer decides how it is stored.</summary>
public interface ICryptoRegulationSurvey
{
    /// <summary>The survey of the named regulation source, or null when no data is available for that source.</summary>
    RegulationSurvey? For(string sourceName);
}
