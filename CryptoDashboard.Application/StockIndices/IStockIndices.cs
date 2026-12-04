using CryptoDashboard.Domain.StockIndices;

namespace CryptoDashboard.Application.StockIndices;

/// <summary>Port: the daily closes of each stock market index. The infrastructure layer decides where the figures come from.</summary>
public interface IStockIndices
{
    /// <summary>One entry per index with candles, in the order of the catalog. Empty when no index data is available.</summary>
    IReadOnlyList<StockIndexLevel> Latest { get; }

    /// <summary>The daily closes of each index with candles, by index code, oldest first. Covers the whole stored history.</summary>
    IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>> History { get; }
}
