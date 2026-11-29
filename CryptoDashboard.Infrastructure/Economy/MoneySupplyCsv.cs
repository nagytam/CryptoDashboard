using System.Globalization;
using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Infrastructure.Economy;

/// <summary>Reads the semicolon-separated money supply files written by CryptoUpdater.</summary>
public static class MoneySupplyCsv
{
    /// <summary>Reads every observation of a file, skipping the blank lines and the header row. Format: <c>2026-10-01;23532.8</c>.</summary>
    public static List<MoneySupplyPoint> ReadPoints(TextReader reader)
    {
        var points = new List<MoneySupplyPoint>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line.StartsWith("Date;", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = line.Split(';');
            points.Add(new MoneySupplyPoint(
                DateOnly.ParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                decimal.Parse(parts[1], CultureInfo.InvariantCulture)));
        }

        return points;
    }
}
