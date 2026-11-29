using System.Text.Json;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Infrastructure.Prices.WebSockets;

namespace CryptoDashboard.Infrastructure.Prices.Kraken;

/// <summary>
/// Reads the messages of Kraken's public WebSocket v2 <c>ticker</c> channel. Numbers are JSON numbers. The channel
/// carries no event time, so the tick is stamped with the time it was received. Returns null for anything that is
/// not a ticker snapshot or update, such as heartbeats, acknowledgements and errors.
/// </summary>
public static class KrakenTickerParser
{
    private const string TickerChannel = "ticker";

    public static LiveTick? Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (!root.TryGetProperty("channel", out var channel) || channel.GetString() != TickerChannel
                || !root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            foreach (var item in data.EnumerateArray())
            {
                return Map(item);
            }

            return null;
        }
        catch (Exception exception) when (exception is JsonException or FormatException or KeyNotFoundException
                                              or InvalidOperationException or InvalidCastException or OverflowException)
        {
            // A malformed message is skipped rather than ending the stream.
            return null;
        }
    }

    /// <summary>The Kraken pair of an application symbol: "BTCUSDT" gives "BTC/USD".</summary>
    public static string Pair(string symbol) => UsdPairs.BaseAsset(symbol) + "/USD";

    private static LiveTick Map(JsonElement item)
    {
        var price = item.GetProperty("last").GetDecimal();
        var volume = item.GetProperty("volume").GetDecimal();
        var vwap = item.GetProperty("vwap").GetDecimal();

        return new LiveTick(
            Symbol: UsdPairs.Symbol(item.GetProperty("symbol").GetString()!.Split('/')[0]),
            Price: price,
            ChangePercent24h: item.GetProperty("change_pct").GetDecimal(),
            High24h: item.GetProperty("high").GetDecimal(),
            Low24h: item.GetProperty("low").GetDecimal(),
            Volume24h: volume,
            QuoteVolume24h: volume * vwap, // Kraken reports the base volume and the VWAP; their product is the quote volume.
            EventTimeUtc: DateTime.UtcNow,
            Source: RealtimeSources.Kraken.Name);
    }
}
