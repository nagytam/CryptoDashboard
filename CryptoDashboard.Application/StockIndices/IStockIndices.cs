using CryptoDashboard.Domain.StockIndices;

namespace CryptoDashboard.Application.StockIndices;

/// <summary>Port: the latest level of each stock market index. The infrastructure layer decides where the figures come from.</summary>
public interface IStockIndices
{
    /// <summary>One entry per index with candles, in the order of the catalog. Empty when no index data is available.</summary>
    IReadOnlyList<StockIndexLevel> Latest { get; }
}
