using CryptoDashboard.Domain.Stocks;

namespace CryptoDashboard.Application.Stocks;

/// <summary>Port: where the stock market data comes from. The infrastructure layer decides how it is stored.</summary>
public interface IStockMarket
{
    /// <summary>The largest companies by market capitalization, largest first. Empty when no stock data is available.</summary>
    IReadOnlyList<Stock> Stocks { get; }
}
