using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Domain.Portfolio;

/// <summary>
/// A price used to value a holding. <see cref="Date"/> is the day of a daily close; it is null for a live tick and for a
/// manual price, which <see cref="IsManual"/> tells apart.
/// </summary>
public sealed record HoldingPrice(decimal Price, DateOnly? Date, bool IsLive = false, bool IsManual = false);

public enum HoldingStatus
{
    /// <summary>The holding has a price and is valued.</summary>
    Priced,

    /// <summary>There is no price for the coin, or none on or before the valuation date.</summary>
    NoPrice,

    /// <summary>The valuation date is before the purchase date, so the holding did not exist yet.</summary>
    NotBoughtYet,
}

/// <summary>
/// One holding valued. <see cref="Value"/> is the amount times the price. <see cref="Cost"/> and <see cref="ProfitLoss"/>
/// are null when the purchase price is unknown or the holding is not priced.
/// </summary>
public sealed record HoldingLine(
    Holding Holding,
    HoldingStatus Status,
    HoldingPrice? Price,
    decimal? Value,
    decimal? Cost,
    decimal? ProfitLoss);

/// <summary>
/// The totals of a valuation. <see cref="Value"/> adds the priced holdings. <see cref="Cost"/> and <see cref="ProfitLoss"/>
/// cover only the priced holdings that have a purchase price, and are null when there are none.
/// <see cref="CostedCount"/> is how many holdings those two totals cover, so a reader can tell that they do not
/// reconcile with <see cref="Value"/> when it is below <see cref="PricedCount"/>.
/// </summary>
public sealed record PortfolioSummary(decimal Value, decimal? Cost, decimal? ProfitLoss, int PricedCount, int Count, int CostedCount = 0);

public static class PortfolioValuation
{
    /// <summary>
    /// Values each holding with its price, looked up with <see cref="HoldingRules.PriceKey"/> in <paramref name="prices"/>.
    /// <paramref name="asOf"/> is the valuation date, or null for the current value. A holding bought after that
    /// date is reported as <see cref="HoldingStatus.NotBoughtYet"/> and left out of the totals.
    /// </summary>
    public static IReadOnlyList<HoldingLine> Value(
        IEnumerable<Holding> holdings,
        IReadOnlyDictionary<string, HoldingPrice> prices,
        DateOnly? asOf)
    {
        var lines = new List<HoldingLine>();
        foreach (var holding in holdings)
        {
            if (asOf is { } date && holding.PurchaseDate is { } bought && bought > date)
            {
                lines.Add(new HoldingLine(holding, HoldingStatus.NotBoughtYet, null, null, null, null));
                continue;
            }

            if (!prices.TryGetValue(HoldingRules.PriceKey(holding), out var price))
            {
                lines.Add(new HoldingLine(holding, HoldingStatus.NoPrice, null, null, null, null));
                continue;
            }

            var value = holding.Amount * price.Price;
            var cost = holding.PurchasePrice is { } purchase ? holding.Amount * purchase : (decimal?)null;
            lines.Add(new HoldingLine(holding, HoldingStatus.Priced, price, value, cost, cost is { } c ? value - c : null));
        }

        return lines;
    }

    public static PortfolioSummary Summarise(IReadOnlyList<HoldingLine> lines)
    {
        var priced = lines.Where(line => line.Status == HoldingStatus.Priced).ToList();
        var withCost = priced.Where(line => line.Cost is not null).ToList();
        return new PortfolioSummary(
            priced.Sum(line => line.Value ?? 0m),
            withCost.Count == 0 ? null : withCost.Sum(line => line.Cost!.Value),
            withCost.Count == 0 ? null : withCost.Sum(line => line.ProfitLoss!.Value),
            priced.Count,
            lines.Count,
            withCost.Count);
    }

    /// <summary>
    /// The price of a coin on a date: the close of that day, or of the most recent day before it when that day has no
    /// candle. Null when the coin has no candle on or before the date.
    /// </summary>
    public static HoldingPrice? PriceOn(CoinHistory coin, DateOnly date)
    {
        var candle = coin.Candles.LastOrDefault(candle => candle.Date <= date);
        return candle is null ? null : new HoldingPrice(candle.Close, candle.Date);
    }
}
