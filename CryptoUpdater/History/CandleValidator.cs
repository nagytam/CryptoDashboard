using System.Globalization;
using CryptoDashboard.Domain.Prices;

namespace CryptoUpdater;

/// <summary>
/// Checks the candles of one coin before anything is written. Drops the rows that break the candle rules (logged),
/// then throws when the data looks wrong: no rows at all, more than 1 % of the rows invalid, or a close that moved
/// more than CandleRules.MaxDailyMove on a newly fetched day.
/// </summary>
internal static class CandleValidator
{
    public static void Validate(string source, string symbol, SortedDictionary<DateOnly, string> rows, HashSet<DateOnly> fetchedDates)
    {
        if (rows.Count == 0)
        {
            throw new InvalidOperationException($"{source} {symbol}: no candles to store.");
        }

        var invalid = new List<DateOnly>();
        foreach (var (date, line) in rows)
        {
            var parts = line.Split(';');
            var problem = CandleRules.Problem(
                ParseDecimal(parts[1]), ParseDecimal(parts[2]), ParseDecimal(parts[3]), ParseDecimal(parts[4]), ParseDecimal(parts[5]));
            if (problem is not null)
            {
                invalid.Add(date);
                Console.Error.WriteLine($"[{source} {symbol}] dropped {date:yyyy-MM-dd}: {problem}.");
            }
        }

        if (invalid.Count * 100 > rows.Count)
        {
            throw new InvalidOperationException(
                $"{source} {symbol}: {invalid.Count} of {rows.Count} candles break the candle rules; nothing is stored.");
        }

        foreach (var date in invalid)
        {
            rows.Remove(date);
        }

        foreach (var date in fetchedDates.Where(rows.ContainsKey).OrderBy(d => d))
        {
            if (rows.TryGetValue(date.AddDays(-1), out var previous)
                && CandleRules.IsLargeMove(ParseDecimal(previous.Split(';')[4]), ParseDecimal(rows[date].Split(';')[4])))
            {
                throw new InvalidOperationException(
                    $"{source} {symbol}: the close on {date:yyyy-MM-dd} moved more than {CandleRules.MaxDailyMove:P0} "
                    + "on the previous day. Check the data before it is stored.");
            }
        }
    }

    private static decimal ParseDecimal(string text) => decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
}
