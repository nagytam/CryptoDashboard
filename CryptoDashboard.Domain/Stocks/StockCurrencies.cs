namespace CryptoDashboard.Domain.Stocks;

/// <summary>The currency a stock is quoted in on its exchange, which its ticker's exchange suffix tells.</summary>
public static class StockCurrencies
{
    /// <summary>
    /// Swiss francs for a SIX ticker (".SW"), forints for a Budapest ticker (".BD"), US dollars otherwise. The stock
    /// data feed stores every stock in US dollars, so this is the currency the price was converted from.
    /// </summary>
    public static string Of(string symbol)
    {
        if (symbol.EndsWith(".SW", StringComparison.Ordinal))
        {
            return "CHF";
        }

        return symbol.EndsWith(".BD", StringComparison.Ordinal) ? "HUF" : "USD";
    }
}
