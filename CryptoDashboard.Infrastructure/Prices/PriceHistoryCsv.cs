using System.Globalization;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Infrastructure.Prices;

/// <summary>Reads the semicolon-separated price files written by CryptoUpdater.</summary>
public static class PriceHistoryCsv
{
    /// <summary>Parses one candle line: <c>2020-01-01;7200.17;7254.80;7174.00;7200.85;16792.97</c>.</summary>
    public static CoinPrice ParseLine(string line)
    {
        var parts = line.Split(';');
        return new CoinPrice(
            DateOnly.ParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture),
            decimal.Parse(parts[1], CultureInfo.InvariantCulture),
            decimal.Parse(parts[2], CultureInfo.InvariantCulture),
            decimal.Parse(parts[3], CultureInfo.InvariantCulture),
            decimal.Parse(parts[4], CultureInfo.InvariantCulture),
            decimal.Parse(parts[5], CultureInfo.InvariantCulture));
    }

    /// <summary>Reads every candle of a file, skipping the blank lines and the header row.</summary>
    public static List<CoinPrice> ReadCandles(TextReader reader)
    {
        var candles = new List<CoinPrice>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line.StartsWith("Date;", StringComparison.Ordinal))
            {
                continue;
            }

            candles.Add(ParseLine(line));
        }

        return candles;
    }

    /// <summary>Reads the UTC time from updated.txt, e.g. "2026-11-28 12:00:00 UTC". Null when the text is not a time.</summary>
    public static DateTime? ParseUpdatedUtc(string? text)
    {
        var trimmed = (text ?? string.Empty).Trim();
        return trimmed.Length >= 19
            && DateTime.TryParseExact(trimmed[..19], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
                ? DateTime.SpecifyKind(time, DateTimeKind.Utc)
                : null;
    }
}
