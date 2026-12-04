using CryptoDashboard.Domain.Stocks;

namespace CryptoDashboard.Application.Stocks;

/// <summary>Figures across the companies of the stock market page.</summary>
public static class StockMarketSummary
{
    /// <summary>The sum of the market capitalizations. A company without a figure adds nothing.</summary>
    public static decimal TotalMarketCap(IEnumerable<Stock> stocks) =>
        stocks.Sum(stock => stock.Fundamentals.MarketCap ?? 0m);

    /// <summary>The date of the newest candle of any company, or null when no company has a candle.</summary>
    public static DateOnly? NewestCandle(IEnumerable<Stock> stocks)
    {
        DateOnly? newest = null;
        foreach (var stock in stocks)
        {
            if (stock.Latest is { } latest && (newest is null || latest.Date > newest))
            {
                newest = latest.Date;
            }
        }

        return newest;
    }
}
