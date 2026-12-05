namespace CryptoDashboard.Domain.Mining;

/// <summary>One day of the hash price: what one terahash per second earns in a day, before electricity and pool fees.</summary>
/// <param name="Date">The day.</param>
/// <param name="UsdPerThsPerDay">The gross revenue of the network per terahash per second, in US dollars a day.</param>
public sealed record HashPriceDay(DateOnly Date, decimal UsdPerThsPerDay);

/// <summary>The revenue and running cost of a miner, for one day.</summary>
/// <param name="RevenueUsd">The revenue after the pool fee, in US dollars.</param>
/// <param name="ElectricityUsd">The electricity the miner uses, in US dollars.</param>
public sealed record MinerDay(decimal RevenueUsd, decimal ElectricityUsd)
{
    /// <summary>Revenue minus electricity, in US dollars a day. Negative when the miner runs at a loss.</summary>
    public decimal ProfitUsd => RevenueUsd - ElectricityUsd;
}

/// <summary>
/// Hash price and miner profitability. The hash price is the daily revenue of the Bitcoin network (block subsidy, the
/// fees and the value of the coins) divided by its hash rate. It is what one terahash per second earns in a day, so it
/// can be compared with the electricity a machine uses for the same terahash. Hardware cost, pool fees beyond the one
/// entered, and the change of the network's difficulty are left out.
/// </summary>
public static class MinerEconomics
{
    private const decimal SecondsPerDay = 86_400m;
    private const decimal JoulesPerKilowattHour = 3_600_000m;

    /// <summary>The electricity one terahash per second uses in a day, in kilowatt-hours, at the given efficiency in joules per terahash.</summary>
    public static decimal KilowattHoursPerThsDay(decimal joulesPerTerahash) =>
        joulesPerTerahash * SecondsPerDay / JoulesPerKilowattHour;

    /// <summary>The electricity cost of one terahash per second in a day, in US dollars.</summary>
    public static decimal ElectricityUsdPerThsDay(decimal joulesPerTerahash, decimal usdPerKilowattHour) =>
        KilowattHoursPerThsDay(joulesPerTerahash) * usdPerKilowattHour;

    /// <summary>The bitcoins the network issues in a day, the block subsidy of the estimated height times the blocks of a day.</summary>
    public static decimal SubsidyBtcPerDay(DateOnly date) =>
        (decimal)BitcoinIssuance.Subsidy(BitcoinIssuance.EstimatedHeight(date)) / BitcoinIssuance.SatoshisPerBitcoin * BitcoinIssuance.BlocksPerDay;

    /// <summary>
    /// The hash price of a day, from its hash rate, its fees and the price of bitcoin. Null when a figure is missing or the
    /// hash rate is not positive.
    /// </summary>
    public static decimal? HashPrice(DateOnly date, decimal? hashRateThs, decimal? feesUsd, decimal? priceUsd)
    {
        if (hashRateThs is not > 0m || feesUsd is null || priceUsd is null)
        {
            return null;
        }

        var revenueUsd = SubsidyBtcPerDay(date) * priceUsd.Value + feesUsd.Value;
        return revenueUsd / hashRateThs.Value;
    }

    /// <summary>
    /// The revenue and electricity of a machine of the given hash rate for one day. The pool fee is a fraction (0.02 is 2%) of the
    /// gross revenue.
    /// </summary>
    public static MinerDay Machine(decimal hashPriceUsdPerThsDay, decimal hashRateThs, decimal joulesPerTerahash, decimal usdPerKilowattHour, decimal poolFee)
    {
        var gross = hashPriceUsdPerThsDay * hashRateThs;
        var electricity = ElectricityUsdPerThsDay(joulesPerTerahash, usdPerKilowattHour) * hashRateThs;
        return new MinerDay(gross * (1m - poolFee), electricity);
    }

    /// <summary>
    /// The bitcoin price at which one terahash per second just pays its electricity, at the network's hash rate and the
    /// rewards of a day. The fees are taken as bitcoin at the given price, so this is an approximation. Null when the
    /// rewards or the hash rate are not positive.
    /// </summary>
    public static decimal? BreakEvenBtcPrice(decimal electricityUsdPerThsDay, decimal hashRateThs, DateOnly date, decimal? feesUsd, decimal? priceUsd)
    {
        if (hashRateThs <= 0m || feesUsd is null || priceUsd is not > 0m)
        {
            return null;
        }

        var rewardBtc = SubsidyBtcPerDay(date) + feesUsd.Value / priceUsd.Value;
        return rewardBtc > 0m ? electricityUsdPerThsDay * hashRateThs / rewardBtc : null;
    }
}
