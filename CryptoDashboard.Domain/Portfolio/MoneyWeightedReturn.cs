using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Domain.Portfolio;

/// <summary>A payment on a day: negative when the user put money in, positive when it came back to the user.</summary>
public sealed record CashFlow(DateOnly Date, decimal Amount);

/// <summary>
/// The money-weighted return of the portfolio. <see cref="AnnualisedPercent"/> is null when it cannot be solved. It covers
/// <see cref="CoveredCount"/> of the <see cref="Count"/> holdings: a holding without a purchase date or a cost price has no
/// cash flow to start from, so it is left out, and so is its income.
/// </summary>
public sealed record MoneyWeightedResult(decimal? AnnualisedPercent, int CoveredCount, int Count, DateOnly? From);

public static class MoneyWeightedReturn
{
    /// <summary>The day count of a year, as the rate of return is annualised.</summary>
    public const int DaysPerYear = 365;

    private const double Tolerance = 1e-9;

    /// <summary>
    /// The annualised internal rate of return of the cash flows (XIRR), in percent: the rate at which their values on the
    /// first day, discounted at 365 days a year, add up to zero. Null with fewer than two flows, when they are all of one
    /// sign, or when no rate in range solves them.
    /// </summary>
    public static decimal? Annualised(IReadOnlyList<CashFlow> flows)
    {
        ArgumentNullException.ThrowIfNull(flows);
        if (flows.Count < 2 || !flows.Any(flow => flow.Amount > 0m) || !flows.Any(flow => flow.Amount < 0m))
        {
            return null;
        }

        var start = flows.Min(flow => flow.Date);
        var years = flows.Select(flow => (flow.Date.DayNumber - start.DayNumber) / (double)DaysPerYear).ToList();
        var amounts = flows.Select(flow => (double)flow.Amount).ToList();

        // Bisection between a loss of almost everything and a very large gain; the value falls as the rate rises.
        double low = -0.999999, high = 100d;
        var lowValue = Npv(low, amounts, years);
        var highValue = Npv(high, amounts, years);
        if (double.IsNaN(lowValue) || double.IsNaN(highValue) || lowValue * highValue > 0d)
        {
            return null;
        }

        for (var step = 0; step < 300 && high - low > Tolerance; step++)
        {
            var middle = (low + high) / 2d;
            var value = Npv(middle, amounts, years);
            if (double.IsNaN(value))
            {
                return null;
            }

            if (value * lowValue > 0d)
            {
                low = middle;
                lowValue = value;
            }
            else
            {
                high = middle;
            }
        }

        return (decimal)((low + high) / 2d * 100d);
    }

    private static double Npv(double rate, IReadOnlyList<double> amounts, IReadOnlyList<double> years)
    {
        var total = 0d;
        for (var i = 0; i < amounts.Count; i++)
        {
            total += amounts[i] / Math.Pow(1d + rate, years[i]);
        }

        return total;
    }

    /// <summary>
    /// The money-weighted return of the holdings in <paramref name="lines"/>, valued today, with the income in
    /// <paramref name="income"/>. Each covered holding is a payment of its cost on its purchase date, its income is a payment
    /// on the day it was paid, converted to US dollars at that day's rate, and its value today is a payment received today.
    /// A holding is covered when it is priced and has a purchase date and a cost price.
    /// </summary>
    public static MoneyWeightedResult For(
        IReadOnlyList<HoldingLine> lines,
        IReadOnlyList<IncomeEntry> income,
        IReadOnlyList<ExchangeRateHistory> rates,
        DateOnly today)
    {
        var covered = lines
            .Where(line => line.Status == HoldingStatus.Priced
                && line.Holding.PurchaseDate is not null
                && line.Cost is not null
                && line.Value is not null)
            .ToList();
        if (covered.Count == 0)
        {
            return new MoneyWeightedResult(null, 0, lines.Count, null);
        }

        var coveredIds = covered.Select(line => line.Holding.Id).ToHashSet();
        var flows = new List<CashFlow>();
        foreach (var line in covered)
        {
            flows.Add(new CashFlow(line.Holding.PurchaseDate!.Value, -line.Cost!.Value));
            flows.Add(new CashFlow(today, line.Value!.Value));
        }

        var holdings = covered.ToDictionary(line => line.Holding.Id, line => line.Holding);
        foreach (var entry in income.Where(entry => coveredIds.Contains(entry.HoldingId) && entry.Date <= today))
        {
            if (IncomeTracking.ToUsd(entry, holdings[entry.HoldingId], rates) is { } usd)
            {
                flows.Add(new CashFlow(entry.Date, usd));
            }
        }

        var from = covered.Min(line => line.Holding.PurchaseDate!.Value);
        return new MoneyWeightedResult(Annualised(flows), covered.Count, lines.Count, from);
    }
}
