namespace CryptoDashboard.Domain.Mortgages;

/// <summary>Where the mortgage rates come from. The name is the key the settings store.</summary>
public sealed record MortgageSource(string Name, string Url);

/// <summary>The mortgage rate sources the application knows about.</summary>
public static class MortgageSources
{
    /// <summary>
    /// CryptoUpdater downloads the comparison of the current mortgage rates of the Swiss providers from VermögensZentrum
    /// and writes it to the mortgages folder of the data, which is embedded in the app.
    /// </summary>
    public static readonly MortgageSource VermogensZentrum = new(
        "VermögensZentrum",
        "https://www.vermoegenszentrum.ch/finanzrechner-und-vergleiche/aktuelle-hypothekarzinsen-im-vergleich");

    public static readonly IReadOnlyList<MortgageSource> All = [VermogensZentrum];
}
