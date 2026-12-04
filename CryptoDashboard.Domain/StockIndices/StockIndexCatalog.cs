namespace CryptoDashboard.Domain.StockIndices;

/// <summary>
/// The major stock market indices of the world, grouped by region. The first index of a country is the one the map
/// colours that country by. Indices of a country without an outline on the map (Hong Kong, Singapore) are listed in
/// the table only. Levels are not converted, so each index keeps its own currency.
/// </summary>
public static class StockIndexCatalog
{
    public static readonly IReadOnlyList<StockIndexDefinition> All =
    [
        // Americas
        new("GSPC", "^GSPC", "S&P 500", "USA", "USD"),
        new("DJI", "^DJI", "Dow Jones Industrial Average", "USA", "USD"),
        new("IXIC", "^IXIC", "Nasdaq Composite", "USA", "USD"),
        new("GSPTSE", "^GSPTSE", "S&P/TSX Composite", "CAN", "CAD"),
        new("MXX", "^MXX", "S&P/BMV IPC", "MEX", "MXN"),
        new("BVSP", "^BVSP", "Ibovespa", "BRA", "BRL"),

        // Europe
        new("FTSE", "^FTSE", "FTSE 100", "GBR", "GBP"),
        new("GDAXI", "^GDAXI", "DAX", "DEU", "EUR"),
        new("FCHI", "^FCHI", "CAC 40", "FRA", "EUR"),
        new("AEX", "^AEX", "AEX", "NLD", "EUR"),
        new("IBEX", "^IBEX", "IBEX 35", "ESP", "EUR"),
        new("FTSEMIB", "FTSEMIB.MI", "FTSE MIB", "ITA", "EUR"),
        new("SSMI", "^SSMI", "Swiss Market Index", "CHE", "CHF"),
        new("OMXS30", "^OMX", "OMX Stockholm 30", "SWE", "SEK"),
        new("ATX", "^ATX", "ATX", "AUT", "EUR"),
        new("BFX", "^BFX", "BEL 20", "BEL", "EUR"),
        new("STOXX50", "^STOXX50E", "Euro Stoxx 50", null, "EUR"),

        // Middle East and Africa
        new("TA125", "^TA125.TA", "TA-125", "ISR", "ILS"),
        new("BIST100", "XU100.IS", "BIST 100", "TUR", "TRY"),
        new("JTOP40", "^J200.JO", "FTSE/JSE Top 40", "ZAF", "ZAR"),

        // Asia and Oceania
        new("N225", "^N225", "Nikkei 225", "JPN", "JPY"),
        new("HSI", "^HSI", "Hang Seng", "HKG", "HKD"),
        new("SSE", "000001.SS", "SSE Composite", "CHN", "CNY"),
        new("SENSEX", "^BSESN", "S&P BSE Sensex", "IND", "INR"),
        new("NIFTY50", "^NSEI", "Nifty 50", "IND", "INR"),
        new("KOSPI", "^KS11", "KOSPI", "KOR", "KRW"),
        new("TWII", "^TWII", "TSEC Weighted Index", "TWN", "TWD"),
        new("STI", "^STI", "Straits Times Index", "SGP", "SGD"),
        new("JKSE", "^JKSE", "Jakarta Composite", "IDN", "IDR"),
        new("AXJO", "^AXJO", "S&P/ASX 200", "AUS", "AUD"),
        new("NZ50", "^NZ50", "S&P/NZX 50", "NZL", "NZD"),
    ];
}
