namespace CryptoDashboard.Domain.StockIndices;

/// <summary>
/// A stock market index the app shows. <see cref="Code"/> is the local name of its file, and <see cref="YahooSymbol"/> is
/// the ticker the data comes from. <see cref="CountryCode"/> is the ISO 3166-1 alpha-3 code of the country the map colours,
/// or null for an index that covers several countries. <see cref="Currency"/> is the ISO 4217 code of the currency the
/// levels are quoted in.
/// </summary>
public sealed record StockIndexDefinition(string Code, string YahooSymbol, string Name, string? CountryCode, string Currency);

/// <summary>
/// The latest level of an index: the close of its newest day and the close of the day before, in the index's currency.
/// </summary>
public sealed record StockIndexLevel(StockIndexDefinition Index, DateOnly Date, decimal Close, decimal? PreviousClose)
{
    /// <summary>The change of the close against the day before, in percent. Null when there is no day before.</summary>
    public decimal? ChangePercent =>
        PreviousClose is { } previous && previous > 0m ? (Close - previous) / previous * 100m : null;
}
