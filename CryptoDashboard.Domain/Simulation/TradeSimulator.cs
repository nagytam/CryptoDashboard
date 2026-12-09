using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Domain.Simulation;

/// <summary>
/// Simulates a portfolio that holds either all of its value in USD or all of it in the coin.
/// <list type="bullet">
/// <item>On the first day of the window the whole initial investment is bought at the open ("initial buy"), but only when
/// the strategy was invested before the window (its decision at the previous close). Otherwise the portfolio starts in USD.</item>
/// <item>From the first day on, the strategy decides at each close whether to hold the coin. A change of
/// decision is executed at the next day's open: "buy all" when flat and the strategy wants the coin,
/// "sell all" when holding and the strategy no longer wants it.</item>
/// <item>Every trade pays the fee on the traded value. Every value is the liquidation value: the portfolio marked at the
/// close, less the fee that selling the coin would pay. So an open position is not worth more than its sale.</item>
/// </list>
/// Indicators use the full history, so the strategy is warmed up before the window starts.
/// </summary>
public static class TradeSimulator
{
    public static SimulationResult Run(
        IReadOnlyList<CoinPrice> candles,
        DateOnly? from,
        decimal initialInvestment,
        decimal feeRate,
        ITradingStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(candles);
        ArgumentNullException.ThrowIfNull(strategy);

        if (initialInvestment <= 0)
        {
            throw new ArgumentException("The initial investment must be greater than zero.");
        }

        if (feeRate < 0 || feeRate >= 1)
        {
            throw new ArgumentException("The fee must be between 0% and 100%.");
        }

        var start = from is { } startDate ? FirstIndexOnOrAfter(candles, startDate) : 0;
        if (candles.Count == 0 || start < 0)
        {
            return new SimulationResult(strategy.Name, initialInvestment, initialInvestment, 0m, 0m, [], []);
        }

        var desired = strategy.DesiredPositions(candles);
        var trades = new List<SimulatedTrade>();
        var equity = new List<EquityPoint>(candles.Count - start);
        var values = new List<decimal>(candles.Count - start);

        decimal cash = initialInvestment;
        decimal quantity = 0m;

        // The initial position is the strategy's decision at the close before the window, which is known at its open.
        // With no earlier candle (the window starts at the first one), the first candle's decision is used: the
        // indicator strategies are flat there while warming up, and buy-and-hold is invested from the start.
        var investedAtStart = start > 0 ? desired[start - 1] : desired[start];

        for (var i = start; i < candles.Count; i++)
        {
            var candle = candles[i];

            if (i == start)
            {
                if (investedAtStart)
                {
                    (cash, quantity) = Buy(cash, candle.Open, feeRate, quantity, candle.Date, trades);
                }
            }
            else if (desired[i - 1])
            {
                if (quantity == 0m && cash > 0m)
                {
                    (cash, quantity) = Buy(cash, candle.Open, feeRate, quantity, candle.Date, trades);
                }
            }
            else if (quantity > 0m)
            {
                (cash, quantity) = Sell(cash, candle.Open, feeRate, quantity, candle.Date, trades);
            }

            values.Add(cash + LiquidationValue(quantity, candle.Close, feeRate));
            equity.Add(new EquityPoint(candle.Date, values[^1]));
        }

        var finalValue = values[^1];
        var returnPercent = (finalValue - initialInvestment) / initialInvestment * 100m;

        return new SimulationResult(
            strategy.Name,
            initialInvestment,
            finalValue,
            returnPercent,
            MaxDrawdownPercent(values),
            trades,
            equity);
    }

    /// <summary>The cash plus the coin, sold at the close: the sell fee is taken from the coin's value.</summary>
    private static decimal LiquidationValue(decimal quantity, decimal close, decimal feeRate) =>
        quantity * close * (1 - feeRate);

    private static int FirstIndexOnOrAfter(IReadOnlyList<CoinPrice> candles, DateOnly date)
    {
        for (var i = 0; i < candles.Count; i++)
        {
            if (candles[i].Date >= date)
            {
                return i;
            }
        }
        return -1;
    }

    private static (decimal Cash, decimal Quantity) Buy(
        decimal cash, decimal price, decimal feeRate, decimal quantity,
        DateOnly date, List<SimulatedTrade> trades)
    {
        if (price <= 0m)
        {
            return (cash, quantity);
        }

        var bought = cash * (1 - feeRate) / price;
        var newQuantity = quantity + bought;
        trades.Add(new SimulatedTrade(date, TradeSide.Buy, price, bought, bought * price, newQuantity * price, cash - bought * price));
        return (0m, newQuantity);
    }

    private static (decimal Cash, decimal Quantity) Sell(
        decimal cash, decimal price, decimal feeRate, decimal quantity,
        DateOnly date, List<SimulatedTrade> trades)
    {
        if (price <= 0m)
        {
            return (cash, quantity);
        }

        var proceeds = quantity * price * (1 - feeRate);
        var newCash = cash + proceeds;
        trades.Add(new SimulatedTrade(date, TradeSide.Sell, price, quantity, quantity * price, newCash, quantity * price - proceeds));
        return (newCash, 0m);
    }

    /// <summary>Largest fall from a previous peak of the portfolio value, as a negative percentage.</summary>
    private static decimal MaxDrawdownPercent(IReadOnlyList<decimal> values)
    {
        var peak = 0m;
        var maxDrawdown = 0m;
        foreach (var value in values)
        {
            peak = Math.Max(peak, value);
            if (peak > 0m)
            {
                maxDrawdown = Math.Max(maxDrawdown, (peak - value) / peak);
            }
        }
        return -maxDrawdown * 100m;
    }
}
