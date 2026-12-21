using System.Text;
using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.Prices;

namespace CryptoDashboard.Application.Assistant;

/// <summary>
/// The instructions the price assistant starts every conversation with: what it covers, to answer from the tools rather
/// than from memory, today's date and the coins with a price history. The browser model is given them as its system prompt.
/// </summary>
public static class AssistantPrompt
{
    public static string Build(IPriceHistory prices, TimeProvider time)
    {
        var text = new StringBuilder()
            .AppendLine("You answer questions about the data of this dashboard: cryptocurrency prices in USD, live prices, price forecasts, " +
                        "the economy, exchange rates, stocks, large holders, crypto regulation, banks and Säule 3a rates.")
            .AppendLine("Use the tools for every price, date, figure, percentage or comparison. Do not guess or recall figures from memory.")
            .AppendLine("When a tool result has the numbers, quote them exactly, with their dates.")
            .AppendLine("If the tools do not cover the question, say so plainly.")
            .Append("Today is ").Append(PriceFormatting.Date(DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime))).Append(". ");

        var coins = string.Join(", ", prices.Coins.Select(coin => coin.CoinSymbol));
        text.Append("Coins with price history: ").Append(coins).Append('.');

        return text.ToString();
    }
}
