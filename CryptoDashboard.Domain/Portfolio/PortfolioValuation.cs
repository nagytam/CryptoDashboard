using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Domain.Portfolio;

/// <summary>
/// A holding the user has entered: a quantity of one coin and, optionally, what the user paid for it in US dollars.
/// The symbol is the coin's base symbol, such as "BTC" (the same as <see cref="CoinHistory.CoinSymbol"/>).
/// </summary>
public sealed record Holding(string Symbol, decimal Quantity, decimal? CostUsd);

/// <summary>One holding valued on a day. The price is the close of the newest candle on or before that day.</summary>
public sealed record HoldingValue(string Symbol, decimal Quantity, decimal PriceUsd, decimal ValueUsd, decimal? CostUsd);

/// <summary>The value of a whole portfolio on a day, in US dollars.</summary>
/// <param name="Date">The day the holdings are valued on.</param>
/// <param name="Lines">The holdings that have a price on or before the day.</param>
/// <param name="UnpricedSymbols">Holdings whose coin has no candle on or before the day. They are not in the total.</param>
public sealed record PortfolioValue(
    DateOnly Date,
    IReadOnlyList<HoldingValue> Lines,
    IReadOnlyList<string> UnpricedSymbols)
{
    /// <summary>The total value of the priced holdings in US dollars.</summary>
    public decimal TotalUsd => Lines.Sum(line => line.ValueUsd);

    /// <summary>The total the user paid for the priced holdings, or null when no priced holding has a cost.</summary>
    public decimal? CostUsd =>
        Lines.Any(line => line.CostUsd is not null) ? Lines.Sum(line => line.CostUsd ?? 0m) : null;

    /// <summary>The gain or loss in US dollars against the cost, or null when there is no cost.</summary>
    public decimal? GainUsd => CostUsd is { } cost ? TotalUsd - cost : null;
}

/// <summary>Values a portfolio from the daily prices. The coins are the daily price history of the chosen source.</summary>
public static class PortfolioValuation
{
    /// <summary>
    /// Values the holdings on the given day. A holding's price is the close of its coin's newest candle on or before
    /// the day, so a day without a candle (a weekend in a source that has none) keeps the price of the day before.
    /// Symbols are matched without case, and a holding with several entries for one coin is valued as each entry.
    /// </summary>
    public static PortfolioValue ValueOn(IReadOnlyList<Holding> holdings, IReadOnlyList<CoinHistory> coins, DateOnly date)
    {
        ArgumentNullException.ThrowIfNull(holdings);
        ArgumentNullException.ThrowIfNull(coins);

        var lines = new List<HoldingValue>();
        var unpriced = new List<string>();
        foreach (var holding in holdings)
        {
            var coin = coins.FirstOrDefault(c => string.Equals(c.CoinSymbol, holding.Symbol, StringComparison.OrdinalIgnoreCase));
            var candle = coin?.Candles.LastOrDefault(c => c.Date <= date);
            if (candle is null)
            {
                unpriced.Add(holding.Symbol);
                continue;
            }

            var price = candle.Close;
            lines.Add(new HoldingValue(holding.Symbol, holding.Quantity, price, holding.Quantity * price, holding.CostUsd));
        }

        return new PortfolioValue(date, lines, unpriced);
    }
}
