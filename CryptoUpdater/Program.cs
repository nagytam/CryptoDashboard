using System.Globalization;
using System.Text.Json;

// CryptoUpdater: downloads daily OHLCV candles from the public Binance REST API
// and maintains one history file per coin, e.g. BTCUSDT.txt:
//
//   Date;Open;High;Low;Close;Volume
//   2020-01-01;7200.17;7254.80;7174.00;7200.85;16792.97
//
// Re-running the tool only fetches days that are missing (and refreshes the latest,
// still-open day), so it is safe to run it as often as you like.
//
// Usage:
//   dotnet run --project CryptoUpdater -- [--output <dir>] [--start <yyyy-MM-dd>]
//
//   --output  Directory the history files are written to (default: ../CryptoDashboard/Data
//             relative to the current directory, which works when run from the repository root).
//   --start   First day to download when a file does not exist yet (default: 2020-01-01).

const string BinanceKlinesUrl = "https://api.binance.com/api/v3/klines";
const int MaxCandlesPerRequest = 1000;

string[] symbols = ["BTCUSDT", "ETHUSDT", "SOLUSDT", "XRPUSDT", "ADAUSDT", "DOGEUSDT"];

var outputDir = "CryptoDashboard/Data";
var startDate = new DateOnly(2020, 1, 1);

for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--output" when i + 1 < args.Length:
            outputDir = args[++i];
            break;
        case "--start" when i + 1 < args.Length:
            startDate = DateOnly.ParseExact(args[++i], "yyyy-MM-dd", CultureInfo.InvariantCulture);
            break;
        default:
            Console.Error.WriteLine($"Unknown or incomplete argument: {args[i]}");
            return 1;
    }
}

if (!Directory.Exists(outputDir))
{
    Directory.CreateDirectory(outputDir);
}

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("CryptoUpdater/1.0");

var today = DateOnly.FromDateTime(DateTime.UtcNow);
var failures = 0;

foreach (var symbol in symbols)
{
    try
    {
        await UpdateSymbolAsync(http, symbol, outputDir, startDate, today);
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"[{symbol}] failed: {ex.Message}");
    }
}

return failures == 0 ? 0 : 1;

static async Task UpdateSymbolAsync(HttpClient http, string symbol, string outputDir, DateOnly startDate, DateOnly today)
{
    var path = Path.Combine(outputDir, $"{symbol}.txt");

    // Existing rows keyed by date, so re-fetched days replace older copies.
    var rows = new SortedDictionary<DateOnly, string>();
    if (File.Exists(path))
    {
        foreach (var line in File.ReadLines(path))
        {
            if (line.Length == 0 || line.StartsWith("Date;", StringComparison.Ordinal))
            {
                continue;
            }
            var date = DateOnly.ParseExact(line[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture);
            rows[date] = line;
        }
    }

    // Fetch from the day after the last stored one (the last stored day is refreshed too).
    var fetchFrom = rows.Count > 0 ? rows.Keys.Max() : startDate;

    var fetched = await FetchDailyCandlesAsync(http, symbol, fetchFrom, today);
    foreach (var (date, line) in fetched)
    {
        rows[date] = line;
    }

    using (var writer = new StreamWriter(path, append: false))
    {
        await writer.WriteLineAsync("Date;Open;High;Low;Close;Volume");
        foreach (var line in rows.Values)
        {
            await writer.WriteLineAsync(line);
        }
    }

    Console.WriteLine($"[{symbol}] {fetched.Count} candle(s) fetched, {rows.Count} total -> {path}");
}

static async Task<List<(DateOnly Date, string Line)>> FetchDailyCandlesAsync(
    HttpClient http, string symbol, DateOnly from, DateOnly to)
{
    var result = new List<(DateOnly, string)>();
    var cursor = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeMilliseconds();
    var end = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeMilliseconds();

    while (cursor < end)
    {
        var url = $"{BinanceKlinesUrl}?symbol={symbol}&interval=1d&startTime={cursor}&endTime={end}&limit={MaxCandlesPerRequest}";
        using var response = await http.GetAsync(url);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var candles = doc.RootElement.EnumerateArray().ToList();
        if (candles.Count == 0)
        {
            break;
        }

        foreach (var candle in candles)
        {
            // Kline layout: [openTime, open, high, low, close, volume, closeTime, ...]
            var openTime = candle[0].GetInt64();
            var date = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeMilliseconds(openTime).UtcDateTime);

            var line = string.Join(';',
                date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                candle[1].GetString(),
                candle[2].GetString(),
                candle[3].GetString(),
                candle[4].GetString(),
                candle[5].GetString());

            result.Add((date, line));
        }

        var lastOpenTime = candles[^1][0].GetInt64();
        cursor = lastOpenTime + 1;

        if (candles.Count < MaxCandlesPerRequest)
        {
            break;
        }

        await Task.Delay(250); // stay well inside Binance's rate limits
    }

    return result;
}
