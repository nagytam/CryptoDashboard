using System.Globalization;
using System.IO.Compression;
using System.Text.Json;

// CryptoUpdater: downloads daily OHLCV candles from the Yahoo Finance chart API
// and maintains one history file per coin, e.g. BTCUSDT.txt.gz. The file is gzip-compressed at the
// highest level (CompressionLevel.SmallestSize). Its content, once decompressed:
//
//   Date;Open;High;Low;Close;Volume
//   2020-01-01;7200.17;7254.80;7174.00;7200.85;16792.97
//
// Re-running the tool only fetches days that are missing (and refreshes the latest,
// still-open day), so it is safe to run it as often as you like.
//
// The US M2 money stock (FRED series M2SL, monthly, seasonally adjusted, billions of USD) is fetched
// in full on every run and written to USDM2.txt.gz, once decompressed:
//
//   Date;Value
//   2020-01-01;15454.7
//
// Whenever a run changes any price or the money supply, the UTC time of that run is written to updated.txt
// in the output directory. The dashboard shows it as the time of the latest data.
//
// Usage:
//   dotnet run --project CryptoUpdater -- [--output <dir>] [--start <yyyy-MM-dd>]
//
//   --output  Directory the history files are written to (default: CryptoDashboard.Infrastructure/Data
//             relative to the current directory, which works when run from the repository root).
//   --start   First day to download when a file does not exist yet (default: 2020-01-01).

const string YahooChartUrl = "https://query1.finance.yahoo.com/v8/finance/chart";
const string FredCsvUrl = "https://fred.stlouisfed.org/graph/fredgraph.csv";

// Local symbol (used for file names) -> Yahoo ticker.
string[] symbols = ["BTCUSDT", "ETHUSDT", "SOLUSDT", "XRPUSDT", "ADAUSDT", "DOGEUSDT"];

// FRED series id "M2SL" (M2 money stock, billions of USD) -> file name.
const string MoneySupplySeriesId = "M2SL";
const string MoneySupplyFileName = "USDM2.txt.gz";

var outputDir = "CryptoDashboard.Infrastructure/Data";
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
// Yahoo rejects requests without a browser-like user agent.
http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; CryptoUpdater/1.0)");

var runStartedUtc = DateTime.UtcNow;
var today = DateOnly.FromDateTime(runStartedUtc);
var failures = 0;
var anyChanged = false;

foreach (var symbol in symbols)
{
    try
    {
        anyChanged |= await UpdateSymbolAsync(http, symbol, outputDir, startDate, today);
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"[{symbol}] failed: {ex.Message}");
    }

    // Be polite to Yahoo between symbols.
    await Task.Delay(500);
}

// FRED resets connections whose user agent has no URL in it, so this client sends a generic one with a URL.
using var fred = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
fred.DefaultRequestHeaders.UserAgent.ParseAdd("CryptoUpdater/1.0 (+https://github.com)");

try
{
    anyChanged |= await UpdateMoneySupplyAsync(fred, outputDir);
}
catch (Exception ex)
{
    failures++;
    Console.Error.WriteLine($"[{MoneySupplySeriesId}] failed: {ex.Message}");
}

if (anyChanged)
{
    var stamp = runStartedUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    await File.WriteAllTextAsync(Path.Combine(outputDir, "updated.txt"), stamp + " UTC" + Environment.NewLine);
}

return failures == 0 ? 0 : 1;

// Returns true when the stored history changed.
static async Task<bool> UpdateSymbolAsync(HttpClient http, string symbol, string outputDir, DateOnly startDate, DateOnly today)
{
    var path = Path.Combine(outputDir, $"{symbol}.txt.gz");

    // Existing rows keyed by date, so re-fetched days replace older copies.
    var rows = new SortedDictionary<DateOnly, string>();
    if (File.Exists(path))
    {
        using var stored = File.OpenRead(path);
        using var gzip = new GZipStream(stored, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line.StartsWith("Date;", StringComparison.Ordinal))
            {
                continue;
            }
            var date = DateOnly.ParseExact(line[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture);
            rows[date] = line;
        }
    }

    // Fetch from the last stored day (it is refreshed too), or from the start date for a new file.
    var fetchFrom = rows.Count > 0 ? rows.Keys.Max() : startDate;

    var before = new Dictionary<DateOnly, string>(rows);

    var fetched = await FetchDailyCandlesAsync(http, YahooTicker(symbol), fetchFrom, today);
    foreach (var (date, line) in fetched)
    {
        rows[date] = line;
    }

    var changed = rows.Count != before.Count
        || rows.Any(kv => !before.TryGetValue(kv.Key, out var old) || old != kv.Value);

    // SmallestSize is the highest compression level: gzip level 9.
    using (var file = File.Create(path))
    using (var gzip = new GZipStream(file, CompressionLevel.SmallestSize))
    using (var writer = new StreamWriter(gzip))
    {
        await writer.WriteLineAsync("Date;Open;High;Low;Close;Volume");
        foreach (var line in rows.Values)
        {
            await writer.WriteLineAsync(line);
        }
    }

    Console.WriteLine($"[{symbol}] {fetched.Count} candle(s) fetched, {rows.Count} total, changed: {changed} -> {path}");
    return changed;
}

// Returns true when the stored money supply series changed.
static async Task<bool> UpdateMoneySupplyAsync(HttpClient http, string outputDir)
{
    var path = Path.Combine(outputDir, MoneySupplyFileName);

    // The series is short and FRED returns all of it, so the file is rebuilt from each download.
    var url = $"{FredCsvUrl}?id={Uri.EscapeDataString(MoneySupplySeriesId)}";
    using var response = await http.GetAsync(url);
    response.EnsureSuccessStatusCode();

    // Rows look like "2026-10-01,23532.8". The header and rows without a value (FRED writes "." for those) are skipped.
    var rows = new List<string> { "Date;Value" };
    using var reader = new StringReader(await response.Content.ReadAsStringAsync());
    while (reader.ReadLine() is { } line)
    {
        var parts = line.Split(',');
        if (parts.Length != 2
            || !DateOnly.TryParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            || !decimal.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            continue;
        }

        rows.Add($"{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)};{value.ToString(CultureInfo.InvariantCulture)}");
    }

    // An empty download would wipe the stored series, so treat it as a failure.
    if (rows.Count == 1)
    {
        throw new InvalidOperationException($"FRED returned no observations for {MoneySupplySeriesId}.");
    }

    var changed = true;
    if (File.Exists(path))
    {
        using var stored = File.OpenRead(path);
        using var gzip = new GZipStream(stored, CompressionMode.Decompress);
        using var storedReader = new StreamReader(gzip);
        var storedLines = new List<string>();
        while (storedReader.ReadLine() is { } line)
        {
            storedLines.Add(line);
        }
        changed = !storedLines.SequenceEqual(rows);
    }

    if (changed)
    {
        using var file = File.Create(path);
        using var gzip = new GZipStream(file, CompressionLevel.SmallestSize);
        using var writer = new StreamWriter(gzip);
        foreach (var row in rows)
        {
            await writer.WriteLineAsync(row);
        }
    }

    Console.WriteLine($"[{MoneySupplySeriesId}] {rows.Count - 1} observation(s), changed: {changed} -> {path}");
    return changed;
}

// "BTCUSDT" -> "BTC-USD". Yahoo quotes these pairs in USD.
static string YahooTicker(string symbol) =>
    symbol.EndsWith("USDT", StringComparison.Ordinal)
        ? $"{symbol[..^4]}-USD"
        : throw new ArgumentException($"Unsupported symbol: {symbol}");

static async Task<List<(DateOnly Date, string Line)>> FetchDailyCandlesAsync(
    HttpClient http, string ticker, DateOnly from, DateOnly to)
{
    // Yahoo's period2 is exclusive, so ask up to and including "to".
    var period1 = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();
    var period2 = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();

    var url = $"{YahooChartUrl}/{Uri.EscapeDataString(ticker)}?period1={period1}&period2={period2}&interval=1d&events=history";
    using var response = await http.GetAsync(url);
    response.EnsureSuccessStatusCode();

    using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    var root = doc.RootElement.GetProperty("chart");

    if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
    {
        throw new InvalidOperationException($"Yahoo error: {error.GetRawText()}");
    }

    var chartResult = root.GetProperty("result")[0];
    if (!chartResult.TryGetProperty("timestamp", out var timestamps) || timestamps.ValueKind != JsonValueKind.Array)
    {
        return [];
    }

    var quote = chartResult.GetProperty("indicators").GetProperty("quote")[0];
    var opens = quote.GetProperty("open");
    var highs = quote.GetProperty("high");
    var lows = quote.GetProperty("low");
    var closes = quote.GetProperty("close");
    var volumes = quote.GetProperty("volume");

    var result = new List<(DateOnly, string)>();
    var index = 0;
    foreach (var timestamp in timestamps.EnumerateArray())
    {
        var position = index++;

        // Yahoo returns null for periods without data; skip those rows.
        if (opens[position].ValueKind != JsonValueKind.Number ||
            highs[position].ValueKind != JsonValueKind.Number ||
            lows[position].ValueKind != JsonValueKind.Number ||
            closes[position].ValueKind != JsonValueKind.Number)
        {
            continue;
        }

        var date = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(timestamp.GetInt64()).UtcDateTime);

        var line = string.Join(';',
            date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            FormatPrice(opens[position].GetDouble()),
            FormatPrice(highs[position].GetDouble()),
            FormatPrice(lows[position].GetDouble()),
            FormatPrice(closes[position].GetDouble()),
            volumes[position].ValueKind == JsonValueKind.Number
                ? FormatPrice(volumes[position].GetDouble())
                : "0");

        result.Add((date, line));
    }

    return result;
}

// Yahoo sends 32-bit floats (e.g. 7200.17431640625, which is 7200.174 at float precision).
// Formatting the float's shortest round-trip string recovers the intended decimal value.
// The result is written as plain decimal text (no exponent), which decimal.Parse in the app expects.
static string FormatPrice(double value)
{
    var shortest = ((float)value).ToString("R", CultureInfo.InvariantCulture);
    var number = decimal.Parse(shortest, NumberStyles.Float, CultureInfo.InvariantCulture);
    return number.ToString(CultureInfo.InvariantCulture);
}
