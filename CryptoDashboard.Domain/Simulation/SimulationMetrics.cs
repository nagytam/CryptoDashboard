namespace CryptoDashboard.Domain.Simulation;

/// <summary>
/// Extra measures of one simulation, beyond its final value, return and drawdown.
/// </summary>
/// <param name="TimeInMarketPercent">The share of the simulated days on which the portfolio holds the coin.</param>
/// <param name="AnnualisedReturnPercent">The return per year, compounded. Null for a period shorter than
/// <see cref="SimulationMetrics.MinDaysForAnnualised"/> days, where a yearly figure would mislead.</param>
/// <param name="WinningTrades">How many closed round trips (a buy and the sell that follows it) made money after fees.</param>
/// <param name="ClosedTrades">How many round trips were closed. A position still open at the end is not counted.</param>
public sealed record SimulationMetrics(
    decimal TimeInMarketPercent,
    decimal? AnnualisedReturnPercent,
    int WinningTrades,
    int ClosedTrades)
{
    /// <summary>The shortest period, in days, for which an annualised return is shown.</summary>
    public const int MinDaysForAnnualised = 30;

    /// <summary>Computes the measures of a simulation result.</summary>
    public static SimulationMetrics For(SimulationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return new SimulationMetrics(
            HeldShare(result),
            Annualised(result),
            WinningRoundTrips(result.Trades, out var closed),
            closed);
    }

    private static decimal HeldShare(SimulationResult result)
    {
        if (result.Equity.Count == 0)
        {
            return 0m;
        }

        // A day counts as held when the last trade on or before it was a buy. Trades are in date order.
        var trades = result.Trades;
        var next = 0;
        var holding = false;
        var heldDays = 0;
        foreach (var day in result.Equity)
        {
            while (next < trades.Count && trades[next].Date <= day.Date)
            {
                holding = trades[next].Side == TradeSide.Buy;
                next++;
            }

            if (holding)
            {
                heldDays++;
            }
        }

        return heldDays * 100m / result.Equity.Count;
    }

    private static decimal? Annualised(SimulationResult result)
    {
        if (result.Equity.Count < 2 || result.InitialInvestment <= 0m)
        {
            return null;
        }

        var days = result.Equity[^1].Date.DayNumber - result.Equity[0].Date.DayNumber;
        if (days < MinDaysForAnnualised)
        {
            return null;
        }

        var growth = (double)(result.FinalValue / result.InitialInvestment);
        if (growth <= 0)
        {
            return -100m;
        }

        var yearly = Math.Pow(growth, 365.25 / days) - 1;
        return (decimal)(yearly * 100);
    }

    /// <summary>
    /// Pairs each sell with the buy before it. A round trip wins when the sell's proceeds after its fee exceed the
    /// buy's cost including its fee. The trades alternate buy and sell, as the simulator produces them.
    /// </summary>
    private static int WinningRoundTrips(IReadOnlyList<SimulatedTrade> trades, out int closed)
    {
        closed = 0;
        var winning = 0;
        SimulatedTrade? lastBuy = null;
        foreach (var trade in trades)
        {
            if (trade.Side == TradeSide.Buy)
            {
                lastBuy = trade;
                continue;
            }

            if (lastBuy is null)
            {
                continue;
            }

            closed++;
            var cost = lastBuy.Amount + lastBuy.Fee;
            var proceeds = trade.Amount - trade.Fee;
            if (proceeds > cost)
            {
                winning++;
            }
            lastBuy = null;
        }

        return winning;
    }
}
