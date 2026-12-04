using System.Globalization;
using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Infrastructure.Economy;

/// <summary>Reads the semicolon-separated yield files written by CryptoUpdater.</summary>
public static class RiskFreeRateCsv
{
    /// <summary>Reads every observation of a file, skipping the blank lines and the header row. Format: <c>2026-11-30;4.93</c>.</summary>
    public static List<RiskFreeRatePoint> ReadPoints(TextReader reader)
    {
        var points = new List<RiskFreeRatePoint>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line.StartsWith("Date;", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = line.Split(';');
            points.Add(new RiskFreeRatePoint(
                DateOnly.ParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                decimal.Parse(parts[1], CultureInfo.InvariantCulture)));
        }

        return points;
    }
}
