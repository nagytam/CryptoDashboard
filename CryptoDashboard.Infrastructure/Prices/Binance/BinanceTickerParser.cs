using System.Globalization;
using System.Text.Json;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Infrastructure.Prices.Binance;

/// <summary>
/// Reads the messages of Binance's individual symbol ticker stream (<c>&lt;symbol&gt;@ticker</c>). Accepts both the
/// raw form and the combined-stream form, which wraps the payload as <c>{"stream":"...","data":{...}}</c>.
/// Returns null for anything else, such as the acknowledgement of a subscription.
/// </summary>
public static class BinanceTickerParser
{
    private const string TickerEvent = "24hrTicker";

    public static LiveTick? Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (root.TryGetProperty("data", out var wrapped))
            {
                root = wrapped;
            }

            if (!root.TryGetProperty("e", out var eventType) || eventType.GetString() != TickerEvent)
            {
                return null;
            }

            return new LiveTick(
                Symbol: root.GetProperty("s").GetString()!,
                Price: Decimal(root, "c"),
                ChangePercent24h: Decimal(root, "P"),
                High24h: Decimal(root, "h"),
                Low24h: Decimal(root, "l"),
                Volume24h: Decimal(root, "v"),
                QuoteVolume24h: Decimal(root, "q"),
                EventTimeUtc: DateTimeOffset.FromUnixTimeMilliseconds(root.GetProperty("E").GetInt64()).UtcDateTime,
                Source: RealtimeSources.Binance.Name);
        }
        catch (Exception exception) when (exception is JsonException or FormatException or KeyNotFoundException
                                              or InvalidOperationException)
        {
            // A malformed message is skipped rather than ending the stream.
            return null;
        }
    }

    // Binance sends every number as a string, e.g. "58739.85000000".
    private static decimal Decimal(JsonElement element, string property) =>
        decimal.Parse(element.GetProperty(property).GetString()!, NumberStyles.Float, CultureInfo.InvariantCulture);
}
