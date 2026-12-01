using System.Globalization;
using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Infrastructure.Economy;

/// <summary>Reads the semicolon-separated exchange rate files written by CryptoUpdater.</summary>
public static class ExchangeRateCsv
{
    /// <summary>Reads every rate of a file, skipping the blank lines and the header row. Format: <c>2026-11-23;1.0894</c>.</summary>
    public static List<ExchangeRatePoint> ReadPoints(TextReader reader)
    {
        var points = new List<ExchangeRatePoint>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line.StartsWith("Date;", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = line.Split(';');
            points.Add(new ExchangeRatePoint(
                DateOnly.ParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                decimal.Parse(parts[1], CultureInfo.InvariantCulture)));
        }

        return points;
    }
}
