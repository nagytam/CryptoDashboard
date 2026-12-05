namespace CryptoDashboard.Domain.Energy;

/// <summary>
/// An estimate of the electricity the Bitcoin network uses, derived from its hash rate and an assumed efficiency of the
/// mining hardware. It is not a measurement: the real figure depends on the hardware in use, its cooling and its power cost.
/// </summary>
public static class BitcoinEnergyEstimate
{
    /// <summary>The efficiency assumed when the user does not set one, in joules per terahash.</summary>
    public const decimal DefaultJoulesPerTerahash = 25m;

    /// <summary>The lowest efficiency the page allows, in joules per terahash (the most efficient hardware in use).</summary>
    public const decimal MinJoulesPerTerahash = 15m;

    /// <summary>The highest efficiency the page allows, in joules per terahash (older hardware).</summary>
    public const decimal MaxJoulesPerTerahash = 40m;

    /// <summary>The average power draw of the network, in gigawatts: hash rate (TH/s) times efficiency (J/TH) gives watts.</summary>
    public static decimal PowerGigawatts(decimal hashRateThs, decimal joulesPerTerahash) =>
        hashRateThs * joulesPerTerahash / 1_000_000_000m;

    /// <summary>The energy used in a day, in gigawatt-hours.</summary>
    public static decimal DailyGigawattHours(decimal hashRateThs, decimal joulesPerTerahash) =>
        PowerGigawatts(hashRateThs, joulesPerTerahash) * 24m;

    /// <summary>The energy used in a year at the given power, in terawatt-hours.</summary>
    public static decimal AnnualTerawattHours(decimal hashRateThs, decimal joulesPerTerahash) =>
        PowerGigawatts(hashRateThs, joulesPerTerahash) * 8760m / 1000m;
}
