using System.Globalization;
using System.Text.Json;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Infrastructure.Prices.WebSockets;

namespace CryptoDashboard.Infrastructure.Prices.Coinbase;

/// <summary>
/// Reads the messages of Coinbase's public Exchange WebSocket <c>ticker</c> channel. Every number is sent as a
/// string. Returns null for anything that is not a ticker, such as subscription acknowledgements and errors.
/// </summary>
public static class CoinbaseTickerParser
{
    private const string TickerType = "ticker";

    public static LiveTick? Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (!root.TryGetProperty("type", out var type) || type.GetString() != TickerType)
            {
                return null;
            }

            var price = Decimal(root, "price");
            var open = Decimal(root, "open_24h");
            var volume = Decimal(root, "volume_24h");

            return new LiveTick(
                Symbol: UsdPairs.Symbol(root.GetProperty("product_id").GetString()!.Split('-')[0]),
                Price: price,
                ChangePercent24h: open == 0m ? 0m : (price - open) / open * 100m,
                High24h: Decimal(root, "high_24h"),
                Low24h: Decimal(root, "low_24h"),
                Volume24h: volume,
                QuoteVolume24h: volume * price, // Coinbase reports the base volume only; this approximates the quote volume.
                EventTimeUtc: DateTimeOffset.Parse(root.GetProperty("time").GetString()!, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal).UtcDateTime,
                Source: RealtimeSources.Coinbase.Name);
        }
        catch (Exception exception) when (exception is JsonException or FormatException or KeyNotFoundException
                                              or InvalidOperationException or OverflowException)
        {
            // A malformed message is skipped rather than ending the stream.
            return null;
        }
    }

    /// <summary>The Coinbase product of an application symbol: "BTCUSDT" gives "BTC-USD".</summary>
    public static string ProductId(string symbol) => UsdPairs.BaseAsset(symbol) + "-USD";

    private static decimal Decimal(JsonElement element, string property) =>
        decimal.Parse(element.GetProperty(property).GetString()!, NumberStyles.Float, CultureInfo.InvariantCulture);
}
