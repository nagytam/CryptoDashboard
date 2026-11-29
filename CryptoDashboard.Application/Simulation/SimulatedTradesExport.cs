using System.Globalization;
using System.Text;
using CryptoDashboard.Domain.Simulation;

namespace CryptoDashboard.Application.Simulation;

/// <summary>The trades of a simulator run as a CSV file, with the fee of each trade.</summary>
public static class SimulatedTradesExport
{
    public static readonly IReadOnlyList<string> Headers =
    [
        "Date", "Coin", "Action", "Price (USD)", "Quantity", "Amount (USD)", "Fee (USD)", "Portfolio after (USD)",
    ];

    /// <summary>
    /// RFC 4180 CSV with a header row, in the order of the trades, using "." as the decimal separator. Fields with a
    /// comma, quote or line break are quoted. Actions are written as "Buy" and "Sell", whatever the UI language.
    /// </summary>
    public static string ToCsv(string coinSymbol, IEnumerable<SimulatedTrade> trades)
    {
        var text = new StringBuilder();
        text.Append(string.Join(',', Headers)).Append("\r\n");

        foreach (var trade in trades)
        {
            text.Append(trade.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',')
                .Append(Escape(coinSymbol)).Append(',')
                .Append(trade.Side == TradeSide.Buy ? "Buy" : "Sell").Append(',')
                .Append(Number(trade.Price)).Append(',')
                .Append(Number(trade.Quantity)).Append(',')
                .Append(Number(trade.Amount)).Append(',')
                .Append(Number(trade.Fee)).Append(',')
                .Append(Number(trade.PortfolioValue))
                .Append("\r\n");
        }

        return text.ToString();
    }

    /// <summary>A file name such as "BTC-simulated-trades.csv".</summary>
    public static string FileName(string coinSymbol) => $"{coinSymbol}-simulated-trades.csv";

    private static string Number(decimal value) => value.ToString("0.##########", CultureInfo.InvariantCulture);

    private static string Escape(string field) =>
        field.IndexOfAny([',', '"', '\r', '\n']) < 0 ? field : "\"" + field.Replace("\"", "\"\"") + "\"";
}
