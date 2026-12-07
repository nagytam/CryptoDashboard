using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Domain.Portfolio;

/// <summary>Where an income payment comes from.</summary>
public enum IncomeKind
{
    Dividend,
    Interest,
    Staking,
    Other,
}

/// <summary>
/// A payment a holding made to the user: a dividend, an interest payment, a staking reward or another payout. The
/// <see cref="Amount"/> is in the holding's price currency (see <see cref="HoldingRules.PriceCurrency"/>), and is
/// converted to US dollars at the exchange rate of its <see cref="Date"/>.
/// </summary>
public sealed record IncomeEntry(Guid Id, Guid HoldingId, DateOnly Date, decimal Amount, IncomeKind Kind, string? Note = null);

/// <summary>What is wrong with an income entry. The presentation layer turns each value into a sentence.</summary>
public enum IncomeProblem
{
    HoldingMissing,
    AmountNotPositive,
    DateInFuture,
    DateBeforePurchase,
    NoteTooLong,
}

/// <summary>The income a holding paid over a period, in US dollars.</summary>
public sealed record HoldingIncome(Holding Holding, decimal Usd, int Count);

/// <summary>
/// The income of the last year. <see cref="Usd"/> is the total of the payments in the year, in US dollars, and
/// <see cref="YieldPercent"/> is that total as a percentage of the value of the priced holdings now, or null when no
/// holding is priced. <see cref="ByHolding"/> is sorted by the amount, largest first.
/// </summary>
public sealed record IncomeSummary(decimal Usd, decimal? YieldPercent, IReadOnlyList<HoldingIncome> ByHolding);

public static class IncomeTracking
{
    /// <summary>The number of days the summary covers: the last year.</summary>
    public const int SummaryDays = 365;

    /// <summary>Checks an entry against the holding it belongs to. Empty when the entry is valid.</summary>
    public static IReadOnlyList<IncomeProblem> Check(IncomeEntry entry, Holding? holding, DateOnly today)
    {
        var problems = new List<IncomeProblem>();
        if (holding is null)
        {
            problems.Add(IncomeProblem.HoldingMissing);
        }

        if (entry.Amount <= 0m)
        {
            problems.Add(IncomeProblem.AmountNotPositive);
        }

        if (entry.Date > today)
        {
            problems.Add(IncomeProblem.DateInFuture);
        }
        else if (holding?.PurchaseDate is { } bought && entry.Date < bought)
        {
            problems.Add(IncomeProblem.DateBeforePurchase);
        }

        if (entry.Note is { Length: > HoldingRules.MaxNoteLength })
        {
            problems.Add(IncomeProblem.NoteTooLong);
        }

        return problems;
    }

    /// <summary>
    /// The amount of an entry in US dollars, at the rate of its date. Null when the rate for that date is missing.
    /// </summary>
    public static decimal? ToUsd(IncomeEntry entry, Holding holding, IReadOnlyList<ExchangeRateHistory> rates) =>
        CurrencyConversion.ConvertAmount(rates, entry.Amount, HoldingRules.PriceCurrency(holding), CurrencyConversion.HubCurrency, entry.Date);

    /// <summary>
    /// The payments of the last <see cref="SummaryDays"/> days up to <paramref name="today"/> from the holdings in
    /// <paramref name="lines"/>. An entry whose holding is not in the lines, or whose rate is missing, is left out.
    /// </summary>
    public static IncomeSummary Summarise(
        IReadOnlyList<IncomeEntry> entries,
        IReadOnlyList<HoldingLine> lines,
        IReadOnlyList<ExchangeRateHistory> rates,
        DateOnly today)
    {
        var holdings = lines.ToDictionary(line => line.Holding.Id, line => line.Holding);
        var start = today.AddDays(-SummaryDays);

        var byHolding = entries
            .Where(entry => entry.Date > start && entry.Date <= today && holdings.ContainsKey(entry.HoldingId))
            .Select(entry => (entry.HoldingId, Usd: ToUsd(entry, holdings[entry.HoldingId], rates)))
            .Where(payment => payment.Usd is not null)
            .GroupBy(payment => payment.HoldingId)
            .Select(group => new HoldingIncome(holdings[group.Key], group.Sum(payment => payment.Usd!.Value), group.Count()))
            .ToList();

        var total = byHolding.Sum(item => item.Usd);
        var value = lines.Where(line => line.Status == HoldingStatus.Priced).Sum(line => line.Value ?? 0m);
        var yield = value > 0m ? total / value * 100m : (decimal?)null;
        return new IncomeSummary(total, yield, byHolding.OrderByDescending(item => item.Usd).ToList());
    }
}
