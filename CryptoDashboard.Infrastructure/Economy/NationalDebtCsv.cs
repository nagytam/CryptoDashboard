using System.Globalization;
using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Infrastructure.Economy;

/// <summary>Reads the semicolon-separated national debt files written by CryptoUpdater.</summary>
public static class NationalDebtCsv
{
    /// <summary>Reads every observation of a file, skipping the blank lines and the header row. Format: <c>2026-07-01;36000000</c>.</summary>
    public static List<NationalDebtPoint> ReadPoints(TextReader reader)
    {
        var points = new List<NationalDebtPoint>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line.StartsWith("Date;", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = line.Split(';');
            points.Add(new NationalDebtPoint(
                DateOnly.ParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                decimal.Parse(parts[1], CultureInfo.InvariantCulture)));
        }

        return points;
    }
}
