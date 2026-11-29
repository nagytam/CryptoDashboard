using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Prices;

/// <summary>The total market capitalization of the tracked coins on one day.</summary>
public sealed record MarketCapPoint(DateOnly Date, decimal Total);

/// <summary>One coin's market capitalization on the latest daily close.</summary>
public sealed record CoinMarketCap(
    string Symbol,
    string Name,
    string CoinSymbol,
    decimal Price,
    decimal CirculatingSupply,
    decimal MarketCap,
    decimal SharePercent,
    decimal? Change24hPercent);

/// <summary>
/// Market capitalization = latest close × circulating supply. The price history holds no supply data, so the
/// supply comes from <see cref="CirculatingSupply"/>.
/// </summary>
public static class MarketCapitalization
{
    /// <summary>
    /// One row per coin that has both a latest candle and a known circulating supply, largest market cap first.
    /// The share is each coin's part of the total of these rows.
    /// </summary>
    public static IReadOnlyList<CoinMarketCap> Compute(
        IEnumerable<CoinHistory> coins,
        IReadOnlyDictionary<string, decimal> circulatingSupply)
    {
        var priced = coins
            .Where(coin => coin.Latest is not null && circulatingSupply.ContainsKey(coin.Symbol))
            .Select(coin => (Coin: coin, Price: coin.Latest!.Close, Supply: circulatingSupply[coin.Symbol]))
            .Select(x => (x.Coin, x.Price, x.Supply, MarketCap: x.Price * x.Supply))
            .ToList();

        var total = priced.Sum(x => x.MarketCap);

        return priced
            .OrderByDescending(x => x.MarketCap)
            .Select(x => new CoinMarketCap(
                x.Coin.Symbol,
                x.Coin.Name,
                x.Coin.CoinSymbol,
                x.Price,
                x.Supply,
                x.MarketCap,
                total == 0 ? 0 : x.MarketCap / total * 100m,
                x.Coin.ChangePercent(1)))
            .ToList();
    }

    /// <summary>The supply in effect on the given day: the last entry dated on or before it. Null before the first entry.</summary>
    /// <remarks>The history must be ordered oldest first.</remarks>
    public static decimal? SupplyOn(IReadOnlyList<DatedSupply> history, DateOnly day)
    {
        decimal? supply = null;
        foreach (var entry in history)
        {
            if (entry.From > day)
            {
                break;
            }

            supply = entry.Supply;
        }

        return supply;
    }

    /// <summary>The sum of the market capitalizations of the given rows.</summary>
    public static decimal Total(IEnumerable<CoinMarketCap> rows) => rows.Sum(row => row.MarketCap);

    /// <summary>
    /// The total market capitalization for each day, oldest first. Only the coins with a supply history are counted,
    /// each with the supply in effect on that day, and only the days on which every one of them has a candle, so a
    /// coin missing a day does not drop the total. A day before a coin's first supply entry does not count for it.
    /// </summary>
    public static IReadOnlyList<MarketCapPoint> History(
        IEnumerable<CoinHistory> coins,
        IReadOnlyDictionary<string, IReadOnlyList<DatedSupply>> supplyHistory)
    {
        var tracked = coins
            .Where(coin => supplyHistory.ContainsKey(coin.Symbol))
            .ToList();
        if (tracked.Count == 0)
        {
            return [];
        }

        // Each coin's market cap per day, keyed by date, for the days on which its supply is known.
        var capByDay = tracked
            .Select(coin => coin.Candles
                .Select(candle => (candle.Date, Cap: candle.Close * SupplyOn(supplyHistory[coin.Symbol], candle.Date)))
                .Where(x => x.Cap is not null)
                .ToDictionary(x => x.Date, x => x.Cap!.Value))
            .ToList();

        var commonDays = capByDay
            .Select(caps => caps.Keys.ToHashSet())
            .Aggregate((all, next) => { all.IntersectWith(next); return all; });

        return commonDays
            .OrderBy(day => day)
            .Select(day => new MarketCapPoint(day, capByDay.Sum(caps => caps[day])))
            .ToList();
    }
}
