using CryptoDashboard.Domain.StockIndices;

namespace CryptoDashboard.Application.Commodities;

/// <summary>Port: the daily closes of each commodity futures series. The infrastructure layer decides where the figures come from.</summary>
public interface ICommodityPrices
{
    /// <summary>The daily closes by commodity code (see <c>CommodityCatalog</c>), oldest first. A commodity without a file has no entry.</summary>
    IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>> History { get; }
}
