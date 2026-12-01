namespace CryptoDashboard.Domain.Economy;

/// <summary>Where an economic series comes from. The name is the key the settings store.</summary>
public sealed record EconomicSource(string Name, string Url);

/// <summary>The money supply sources the application knows about.</summary>
public static class MoneySupplySources
{
    /// <summary>
    /// The St. Louis Fed. CryptoUpdater downloads the M2 money stock series M2SL from FRED, and it is embedded in the app.
    /// </summary>
    public static readonly EconomicSource Fred = new("FRED", "https://fred.stlouisfed.org/");

    public static readonly IReadOnlyList<EconomicSource> All = [Fred];
}

/// <summary>The national debt sources the application knows about.</summary>
public static class NationalDebtSources
{
    /// <summary>
    /// The St. Louis Fed. CryptoUpdater downloads the total public debt series GFDEBTN from FRED, and it is embedded in the app.
    /// </summary>
    public static readonly EconomicSource Fred = new("FRED", "https://fred.stlouisfed.org/");

    public static readonly IReadOnlyList<EconomicSource> All = [Fred];
}

/// <summary>The inflation sources the application knows about.</summary>
public static class InflationSources
{
    /// <summary>
    /// The St. Louis Fed. CryptoUpdater downloads the consumer price index series CPIAUCSL from FRED, and it is embedded in the app.
    /// </summary>
    public static readonly EconomicSource Fred = new("FRED", "https://fred.stlouisfed.org/");

    public static readonly IReadOnlyList<EconomicSource> All = [Fred];
}
