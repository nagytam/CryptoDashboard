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
    // Large one-day moves that were checked by hand and are real market moves, not bad prints. A day is listed here only when the
    // move holds in the days after it (the new level stays), or when another venue shows the same close. Listed by symbol and day,
    // for any source, so the rule still stops a bad print on any other day.
    private static readonly HashSet<(string Symbol, DateOnly Date)> ConfirmedLargeMoves =
    [
        ("BCHUSDT", new DateOnly(2017, 11, 10)), // Yahoo: 654 -> 1,007, and 1,340 the day after.
        ("BCHUSDT", new DateOnly(2021, 5, 5)),   // Binance and Coinbase: 951 -> 1,453, and it holds.
        ("DOTUSDT", new DateOnly(2020, 8, 22)),  // Yahoo and Binance: 2.88 -> 4.48 on the first trading days, and it holds.
        ("TRXUSDT", new DateOnly(2017, 12, 13)), // Yahoo: 0.0076 -> 0.0165, and 0.0489 by 20 December.
        ("TRXUSDT", new DateOnly(2024, 12, 3)),  // Binance and Yahoo: 0.221 -> 0.433 (Yahoo close 0.426), with a high of 0.44 that day.
        ("LTCUSDT", new DateOnly(2017, 3, 30)),  // Yahoo: 4.19 -> 6.98, and 11.09 by 5 April.
        ("BCHUSDT", new DateOnly(2018, 12, 20)), // Yahoo: 128 -> 194 after a rebound from 82, and it holds around 195.
        ("TRXUSDT", new DateOnly(2017, 12, 16)), // Yahoo: 0.0184 -> 0.0363, and 0.0489 by 20 December.
        ("BCHUSDT", new DateOnly(2024, 3, 2)),   // Yahoo and Binance: 316 -> 501, and it holds around 470.
        ("LTCUSDT", new DateOnly(2017, 12, 12)), // Yahoo and Coinbase: 214 -> 316, and it holds around 300.
        ("TRXUSDT", new DateOnly(2018, 1, 2)),   // Yahoo: 0.0517 -> 0.0787, and 0.208 by 4 January, which holds.
        ("TRXUSDT", new DateOnly(2018, 1, 4)),   // Yahoo: 0.0947 -> 0.208, and it holds around 0.22.
    ];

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
            if (ConfirmedLargeMoves.Contains((symbol, date)))
            {
                continue;
            }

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
