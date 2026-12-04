namespace CryptoUpdater;

/// <summary>The companies the stock market page can show.</summary>
internal static class StockUniverse
{
    /// <summary>How many companies the stock market page lists: the largest by market capitalization.</summary>
    public const int TopCount = 20;

    /// <summary>
    /// The candidates: large companies quoted in US dollars on a US exchange (ADRs included). The companies with the
    /// largest market capitalization of these are the ones shown, so a company outside this list is never shown.
    /// </summary>
    public static readonly string[] Candidates =
    [
        "AAPL", "MSFT", "NVDA", "GOOGL", "AMZN", "META", "AVGO", "TSLA", "BRK-B", "TSM",
        "LLY", "JPM", "WMT", "V", "ORCL", "MA", "XOM", "NFLX", "COST", "JNJ",
        "PG", "HD", "BAC", "ABBV", "KO", "PLTR", "MRK", "CVX", "AMD", "ASML",
        "NVO", "SAP", "WFC", "CSCO", "IBM", "UNH", "PEP", "MCD", "CRM", "ADBE",
        "LIN", "TMO", "ACN", "AZN", "NOW", "TXN", "QCOM", "INTU", "DIS", "GE",
        "TM", "BABA",
    ];
}
