namespace CryptoUpdater;

/// <summary>The companies the stock market page can show.</summary>
internal static class StockUniverse
{
    /// <summary>How many companies the stock market page lists: the largest by market capitalization.</summary>
    public const int TopCount = 20;

    /// <summary>
    /// The US candidates: large companies quoted in US dollars on a US exchange (ADRs included).
    /// </summary>
    private static readonly string[] UsCandidates =
    [
        "AAPL", "MSFT", "NVDA", "GOOGL", "AMZN", "META", "AVGO", "TSLA", "BRK-B", "TSM",
        "LLY", "JPM", "WMT", "V", "ORCL", "MA", "XOM", "NFLX", "COST", "JNJ",
        "PG", "HD", "BAC", "ABBV", "KO", "PLTR", "MRK", "CVX", "AMD", "ASML",
        "NVO", "SAP", "WFC", "CSCO", "IBM", "UNH", "PEP", "MCD", "CRM", "ADBE",
        "LIN", "TMO", "ACN", "AZN", "NOW", "TXN", "QCOM", "INTU", "DIS", "GE",
        "TM", "BABA",
    ];

    /// <summary>
    /// The Swiss candidates: the companies of the Swiss Market Index, quoted in Swiss francs on the SIX Swiss Exchange.
    /// The list is the index composition of late 2025 and is not checked against each index review.
    /// </summary>
    private static readonly string[] SwissCandidates =
    [
        "ABBN.SW", "ALC.SW", "CFR.SW", "GEBN.SW", "GIVN.SW", "HOLN.SW", "KNIN.SW", "LOGN.SW", "LONN.SW", "NESN.SW",
        "NOVN.SW", "PGHN.SW", "ROG.SW", "SCMN.SW", "SIKA.SW", "SLHN.SW", "SOON.SW", "SREN.SW", "UBSG.SW", "ZURN.SW",
    ];

    /// <summary>
    /// The Hungarian candidates: the companies of the BUX, the Budapest Stock Exchange index, quoted in forints on the BSE.
    /// The list is the index composition of the October 2026 basket, taken from a secondary source; the tickers are Yahoo's
    /// ".BD" tickers, and a ticker Yahoo does not quote is skipped with a log line.
    /// </summary>
    private static readonly string[] HungarianCandidates =
    [
        "4IG.BD", "ALTEO.BD", "ANY.BD", "APPENINN.BD", "AUTOWALLIS.BD", "GRANIT.BD", "GSPARK.BD", "MASTERPLAST.BD", "MBH.BD",
        "MOL.BD", "MTELEKOM.BD", "OPUS.BD", "OTP.BD", "PANNERGY.BD", "RICHTER.BD", "SPLUS.BD", "WABERERS.BD",
    ];

    /// <summary>
    /// The candidates: the US, the Swiss and the Hungarian companies. The companies with the largest market capitalization
    /// of these are the ones shown, in US dollars, so a company outside this list is never shown.
    /// </summary>
    public static readonly string[] Candidates = [.. UsCandidates, .. SwissCandidates, .. HungarianCandidates];

    /// <summary>
    /// The currency a candidate is quoted in: Swiss francs for a SIX ticker (".SW"), forints for a Budapest ticker (".BD"),
    /// US dollars otherwise.
    /// </summary>
    public static string CurrencyOf(string symbol)
    {
        if (symbol.EndsWith(".SW", StringComparison.Ordinal))
        {
            return "CHF";
        }

        return symbol.EndsWith(".BD", StringComparison.Ordinal) ? "HUF" : "USD";
    }
}
