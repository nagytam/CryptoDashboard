using System.Text.Json;
using CryptoDashboard.Domain.Network;

namespace CryptoDashboard.Infrastructure.BitcoinNetwork.Mempool;

/// <summary>
/// Reads the messages of the mempool.space WebSocket. A new block arrives as <c>{"block":{...}}</c>, and a list of
/// recent blocks as <c>{"blocks":[...]}</c>; both use the block object of the mempool.space REST API. Anything else
/// (acknowledgements, mempool and fee updates) gives an empty list. A block object without its hash, height or time is skipped.
/// </summary>
public static class MempoolBlockParser
{
    public static IReadOnlyList<BitcoinBlock> Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return [];
            }

            var blocks = new List<BitcoinBlock>();
            if (root.TryGetProperty("block", out var single) && ReadBlock(single) is { } block)
            {
                blocks.Add(block);
            }

            if (root.TryGetProperty("blocks", out var many) && many.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in many.EnumerateArray())
                {
                    if (ReadBlock(item) is { } listed)
                    {
                        blocks.Add(listed);
                    }
                }
            }

            return blocks;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static BitcoinBlock? ReadBlock(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object
            || !TryString(element, "id", out var hash)
            || !TryLong(element, "height", out var height)
            || !TryLong(element, "timestamp", out var timestamp))
        {
            return null;
        }

        var transactionCount = TryLong(element, "tx_count", out var count) ? (int)count : 0;
        var size = TryLong(element, "size", out var bytes) ? bytes : 0;
        var weight = TryLong(element, "weight", out var weightUnits) ? weightUnits : 0;

        string? poolName = null;
        long? totalFees = null;
        if (element.TryGetProperty("extras", out var extras) && extras.ValueKind == JsonValueKind.Object)
        {
            if (extras.TryGetProperty("pool", out var pool) && pool.ValueKind == JsonValueKind.Object && TryString(pool, "name", out var name))
            {
                poolName = name;
            }

            if (TryLong(extras, "totalFees", out var fees))
            {
                totalFees = fees;
            }
        }

        return new BitcoinBlock(
            height,
            hash,
            DateTimeOffset.FromUnixTimeSeconds(timestamp),
            transactionCount,
            size,
            weight,
            poolName,
            totalFees);
    }

    private static bool TryString(JsonElement element, string property, out string value)
    {
        if (element.TryGetProperty(property, out var item) && item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } text)
        {
            value = text;
            return true;
        }

        value = "";
        return false;
    }

    private static bool TryLong(JsonElement element, string property, out long value)
    {
        if (element.TryGetProperty(property, out var item) && item.ValueKind == JsonValueKind.Number && item.TryGetInt64(out value))
        {
            return true;
        }

        value = 0;
        return false;
    }
}
