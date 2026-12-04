using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Domain.Stocks;

/// <summary>
/// The valuation figures of a company, as the data source reports them. A figure the source does not have is null.
/// Percentages are percent values (4.1 means 4.1 %). Money is in US dollars.
/// </summary>
public sealed record StockValuation(
    decimal? TrailingPe,
    decimal? ForwardPe,
    decimal? TrailingEps,
    decimal? ForwardEps,
    decimal? PriceToBook,
    decimal? DividendYieldPercent,
    decimal? Beta,
    decimal? FiftyTwoWeekHigh,
    decimal? FiftyTwoWeekLow,
    decimal? AnalystTargetPrice);

/// <summary>
/// The financial figures of a company's latest reported year. A figure the source does not have is null.
/// Percentages are percent values. Money is in US dollars.
/// </summary>
public sealed record StockFinancials(
    decimal? Revenue,
    decimal? RevenueGrowthPercent,
    decimal? GrossMarginPercent,
    decimal? OperatingMarginPercent,
    decimal? ProfitMarginPercent,
    decimal? ReturnOnEquityPercent,
    decimal? TotalDebt,
    decimal? TotalCash,
    decimal? FreeCashFlow);

/// <summary>
/// One company of the stock market page: its rank by market capitalization on the snapshot day, its profile and its
/// figures. <see cref="AsOf"/> is the day of the last closed trading session the figures belong to.
/// </summary>
public sealed record StockFundamentals(
    int Rank,
    string Symbol,
    string Name,
    string Exchange,
    string Sector,
    string Industry,
    long? Employees,
    decimal? MarketCap,
    decimal? SharesOutstanding,
    string Recommendation,
    DateOnly AsOf,
    StockValuation Valuation,
    StockFinancials Financials);

/// <summary>A company with its fundamentals and its daily candles in ascending date order.</summary>
public sealed record Stock(StockFundamentals Fundamentals, IReadOnlyList<CoinPrice> Candles)
{
    public string Symbol => Fundamentals.Symbol;

    public string Name => Fundamentals.Name;

    public CoinPrice? Latest => Candles.Count > 0 ? Candles[^1] : null;

    /// <summary>Percentage change of the close versus the given number of trading days earlier.</summary>
    public decimal? ChangePercent(int daysBack)
    {
        if (Candles.Count <= daysBack || Latest is null)
        {
            return null;
        }

        var previous = Candles[^(daysBack + 1)].Close;
        return previous == 0 ? null : (Latest.Close - previous) / previous * 100m;
    }
}
