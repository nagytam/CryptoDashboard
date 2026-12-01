using System.Globalization;
using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Infrastructure.Economy;

/// <summary>Reads the semicolon-separated consumer price files written by CryptoUpdater.</summary>
public static class ConsumerPriceCsv
{
    /// <summary>Reads every observation of a file, skipping the blank lines and the header row. Format: <c>2026-10-01;337.476</c>.</summary>
    public static List<ConsumerPricePoint> ReadPoints(TextReader reader)
    {
        var points = new List<ConsumerPricePoint>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line.StartsWith("Date;", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = line.Split(';');
            points.Add(new ConsumerPricePoint(
                DateOnly.ParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                decimal.Parse(parts[1], CultureInfo.InvariantCulture)));
        }

        return points;
    }
}
