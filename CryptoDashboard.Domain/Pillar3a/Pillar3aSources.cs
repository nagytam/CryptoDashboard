namespace CryptoDashboard.Domain.Pillar3a;

/// <summary>Where the Säule 3a account rates come from. The name is the key the settings store.</summary>
public sealed record Pillar3aSource(string Name, string Url);

/// <summary>The Säule 3a account rate sources the application knows about.</summary>
public static class Pillar3aSources
{
    /// <summary>
    /// CryptoUpdater downloads the comparison of the account rates of the Swiss providers from VermögensZentrum and
    /// writes it to the pillar3a folder of the data, which is embedded in the app.
    /// </summary>
    public static readonly Pillar3aSource VermogensZentrum = new(
        "VermögensZentrum",
        "https://www.vermoegenszentrum.ch/finanzrechner-und-vergleiche/saeule-3a-aktuelle-zinsen-im-vergleich");

    public static readonly IReadOnlyList<Pillar3aSource> All = [VermogensZentrum];
}
