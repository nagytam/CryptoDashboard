namespace CryptoDashboard.Domain.Treasuries;

/// <summary>
/// One company that holds bitcoin, on one day: its bitcoin holdings, what they cost and what they are worth, and its stock
/// figures. The money figures are in US dollars; a figure the source does not have, or that has no exchange rate, is null.
/// The company list comes from CoinGecko, the stock figures from Yahoo Finance (see CryptoUpdater's BitcoinTreasuryUpdater).
/// </summary>
/// <param name="Date">The UTC day the row was taken.</param>
/// <param name="Symbol">The ticker as CoinGecko writes it, e.g. MSTR.US or 3350.T.</param>
/// <param name="Name">The company's name.</param>
/// <param name="Country">The ISO country code of the company.</param>
/// <param name="Holdings">The bitcoin held.</param>
/// <param name="EntryValueUsd">What the bitcoin cost, in US dollars, when the company reports it.</param>
/// <param name="CurrentValueUsd">What the bitcoin held is worth on the day, in US dollars.</param>
/// <param name="SupplyShare">The holdings as a percentage of the bitcoin supply.</param>
/// <param name="Exchange">The exchange the shares are quoted on.</param>
/// <param name="Currency">The currency of the share price, as the exchange quotes it (for example USD or JPY).</param>
/// <param name="PriceUsd">The share price in US dollars.</param>
/// <param name="MarketCapUsd">The market capitalization in US dollars.</param>
/// <param name="SharesOutstanding">The number of shares outstanding.</param>
/// <param name="High52WeekUsd">The highest price of the last 52 weeks, in US dollars.</param>
/// <param name="Low52WeekUsd">The lowest price of the last 52 weeks, in US dollars.</param>
/// <param name="ChangePercent">The percentage change of the share price on the day.</param>
public sealed record BitcoinTreasuryCompanyDay(
    DateOnly Date,
    string Symbol,
    string Name,
    string Country,
    decimal Holdings,
    decimal? EntryValueUsd,
    decimal? CurrentValueUsd,
    decimal? SupplyShare,
    string Exchange,
    string Currency,
    decimal? PriceUsd,
    decimal? MarketCapUsd,
    decimal? SharesOutstanding,
    decimal? High52WeekUsd,
    decimal? Low52WeekUsd,
    decimal? ChangePercent)
{
    /// <summary>The average price paid for one bitcoin, in US dollars, or null when the cost is not known.</summary>
    public decimal? AverageCostUsd => EntryValueUsd is > 0m && Holdings > 0m ? EntryValueUsd / Holdings : null;

    /// <summary>The value of the bitcoin held at the day's price, in US dollars, minus its cost, as a percentage of the cost. Null without a cost.</summary>
    public decimal? UnrealizedGainPercent =>
        EntryValueUsd is > 0m && CurrentValueUsd is { } value ? (value - EntryValueUsd.Value) / EntryValueUsd.Value * 100m : null;

    /// <summary>The bitcoin price the company's holdings are valued at, in US dollars, or null when the value is not known.</summary>
    public decimal? BitcoinPriceUsd => CurrentValueUsd is { } value && Holdings > 0m ? value / Holdings : null;

    /// <summary>
    /// The market capitalization divided by the value of the bitcoin held (the "mNAV"). Above 1 the shares cost more than the
    /// bitcoin they hold; below 1 they cost less. Null when either figure is unknown.
    /// </summary>
    public decimal? MarketToNav => MarketCapUsd is { } market && CurrentValueUsd is > 0m ? market / CurrentValueUsd.Value : null;
}

/// <summary>The figures of the companies that the page and the assistant show.</summary>
public static class BitcoinTreasuryMetrics
{
    /// <summary>The latest row of each company, the largest holding first (ties by name).</summary>
    public static IReadOnlyList<BitcoinTreasuryCompanyDay> Latest(IEnumerable<BitcoinTreasuryCompanyDay> rows) =>
        rows.GroupBy(row => row.Symbol, StringComparer.Ordinal)
            .Select(group => group.OrderBy(row => row.Date).Last())
            .OrderByDescending(row => row.Holdings)
            .ThenBy(row => row.Name, StringComparer.Ordinal)
            .ToList();

    /// <summary>The change in the holdings since the company's previous stored row, or null when it has only one row.</summary>
    public static decimal? HoldingsChange(IEnumerable<BitcoinTreasuryCompanyDay> companyRows)
    {
        var ordered = companyRows.OrderBy(row => row.Date).ToList();
        return ordered.Count < 2 ? null : ordered[^1].Holdings - ordered[^2].Holdings;
    }

    /// <summary>The totals of the latest rows: the holdings, their value, their share of the supply and the median mNAV.</summary>
    public static BitcoinTreasurySummary Summarize(IReadOnlyList<BitcoinTreasuryCompanyDay> latest)
    {
        var ratios = latest.Select(row => row.MarketToNav).Where(ratio => ratio is not null).Select(ratio => ratio!.Value).OrderBy(ratio => ratio).ToList();
        decimal? median = null;
        if (ratios.Count % 2 == 1)
        {
            median = ratios[ratios.Count / 2];
        }
        else if (ratios.Count > 0)
        {
            median = (ratios[ratios.Count / 2 - 1] + ratios[ratios.Count / 2]) / 2m;
        }

        return new BitcoinTreasurySummary(
            Companies: latest.Count,
            TotalHoldings: latest.Sum(row => row.Holdings),
            TotalValueUsd: latest.Where(row => row.CurrentValueUsd is not null).Sum(row => row.CurrentValueUsd!.Value),
            TotalSupplyShare: latest.Where(row => row.SupplyShare is not null).Sum(row => row.SupplyShare!.Value),
            MedianMarketToNav: median);
    }
}

/// <summary>The totals of the companies: the number of companies, the bitcoin they hold and its value, and the median mNAV.</summary>
public sealed record BitcoinTreasurySummary(
    int Companies,
    decimal TotalHoldings,
    decimal TotalValueUsd,
    decimal TotalSupplyShare,
    decimal? MedianMarketToNav);
