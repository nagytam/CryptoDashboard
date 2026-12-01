using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using CryptoDashboard.Domain.Prices;

// CryptoUpdater: downloads daily OHLCV candles from three daily sources and maintains one history file per
// coin and source, e.g. BTCUSDT.txt.gz (Yahoo Finance chart API, in the output directory),
// binance/BTCUSDT.txt.gz (Binance public market data API, in the "binance" subdirectory) and
// coinbase/BTCUSDT.txt.gz (Coinbase Exchange market data API, in the "coinbase" subdirectory). The file is
// gzip-compressed at the highest level (CompressionLevel.SmallestSize). Its content, once decompressed:
//
//   Date;Open;High;Low;Close;Volume
//   2020-01-01;7200.17;7254.80;7174.00;7200.85;16792.97
//
// Only days that have ended (UTC) are stored. Re-running the tool fetches the days that are missing and the
// last stored day again, so it is safe to run it as often as you like.
//
// The US M2 money stock (FRED series M2SL, monthly, seasonally adjusted, billions of USD) is fetched
// in full on every run and written to USDM2.txt.gz, once decompressed:
//
//   Date;Value
//   2020-01-01;15454.7
//
// The total public debt of the US federal government (FRED series GFDEBTN, quarterly, millions of USD) is
// written the same way to USDDebt.txt.gz:
//
//   Date;Value
//   2026-07-01;39000000
//
// The US consumer price index for all urban consumers (FRED series CPIAUCSL, monthly, seasonally adjusted, index
// 1982-1984 = 100) is written the same way to USDCPI.txt.gz:
//
//   Date;Value
//   2026-10-01;337.476
//
// The daily US dollar exchange rates of the Federal Reserve's H.10 release (FRED series DEXUSEU, DEXJPUS, ...) are
// written the same way to the "fx" subdirectory, one file per series, e.g. fx/DEXUSEU.txt.gz. Each series is listed in
// exchangeRateSeries below. The value is as FRED publishes it, and the direction differs by series: DEXUSEU is US dollars
// per euro, DEXJPUS is yen per US dollar. The app's EmbeddedExchangeRates keeps the direction. Days without a rate
// (weekends and holidays) are not stored:
//
//   Date;Value
//   2026-11-23;1.0894
//
// Whenever a run changes any price, the money supply, the national debt, the consumer price index or an exchange rate, the UTC time of that run is written to
// updated.txt in the output directory. The dashboard shows it as the time of the latest data.
//
// Usage:
//   dotnet run --project CryptoUpdater -- [--output <dir>] [--start <yyyy-MM-dd>]
//
//   --output  Directory the history files are written to (default: CryptoDashboard.Infrastructure/Data
//             relative to the current directory, which works when run from the repository root).
//   --start   First day to download when a file does not exist yet (default: 2020-01-01). The Yahoo files of
//             BTCUSDT and ETHUSDT start earlier, on their first trade day (see yahooFirstDays), and are
//             extended back to it on the next run.

const string YahooChartUrl = "https://query1.finance.yahoo.com/v8/finance/chart";
// Binance's public market data mirror: the same klines as api.binance.com, without its regional restrictions.
const string BinanceKlinesUrl = "https://data-api.binance.vision/api/v3/klines";
const string BinanceSubdirectory = "binance";
const int BinanceMaxCandlesPerRequest = 1000;
const long MillisecondsPerDay = 86_400_000;
// Coinbase Exchange's public market data API. It quotes the pairs in USD and returns at most 300 candles per request.
const string CoinbaseProductsUrl = "https://api.exchange.coinbase.com/products";
const string CoinbaseSubdirectory = "coinbase";
const int CoinbaseMaxCandlesPerRequest = 300;
const int CoinbaseDailyGranularitySeconds = 86_400;
// Coinbase allows about 10 public requests per second; stay well under that.
const int CoinbaseDelayMilliseconds = 350;
const string FredCsvUrl = "https://fred.stlouisfed.org/graph/fredgraph.csv";

// Local symbol (used for file names). Yahoo maps it to a ticker, Binance uses it as is, Coinbase maps it to a product.
string[] symbols = ["BTCUSDT", "ETHUSDT", "SOLUSDT", "XRPUSDT", "ADAUSDT", "DOGEUSDT"];

// The first day Yahoo has a candle for a coin (its first trade date). Yahoo's history for these coins reaches back
// before --start, so their Yahoo files begin here, and a file that starts later is extended back to this day.
Dictionary<string, DateOnly> yahooFirstDays = new()
{
    ["BTCUSDT"] = new DateOnly(2014, 9, 17),
    ["ETHUSDT"] = new DateOnly(2017, 11, 9),
    ["SOLUSDT"] = new DateOnly(2020, 4, 10),
    ["XRPUSDT"] = new DateOnly(2017, 11, 9),
    ["ADAUSDT"] = new DateOnly(2017, 11, 9),
    ["DOGEUSDT"] = new DateOnly(2017, 11, 9),
};

// FRED series ids and the file names they are written to.
const string MoneySupplySeriesId = "M2SL";
const string MoneySupplyFileName = "USDM2.txt.gz";
const string NationalDebtSeriesId = "GFDEBTN";
const string NationalDebtFileName = "USDDebt.txt.gz";
const string ConsumerPriceSeriesId = "CPIAUCSL";
const string ConsumerPriceFileName = "USDCPI.txt.gz";

// FRED's daily exchange rate series (H.10). Each is stored in the "fx" subdirectory under the series id.
const string FxSubdirectory = "fx";
string[] exchangeRateSeries = ["DEXUSEU", "DEXUSUK", "DEXUSAL", "DEXJPUS", "DEXCAUS", "DEXSZUS", "DEXCHUS", "DEXINUS", "DEXKOUS", "DEXMXUS"];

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

var binanceDir = Path.Combine(outputDir, BinanceSubdirectory);
var coinbaseDir = Path.Combine(outputDir, CoinbaseSubdirectory);
var fxDir = Path.Combine(outputDir, FxSubdirectory);
foreach (var directory in new[] { outputDir, binanceDir, coinbaseDir, fxDir })
{
    if (!Directory.Exists(directory))
    {
        Directory.CreateDirectory(directory);
    }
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
        anyChanged |= await UpdateSymbolAsync("Yahoo", symbol, outputDir, startDate, today,
            (local, from, to) => FetchDailyCandlesAsync(http, YahooTicker(local), from, to),
            yahooFirstDays.TryGetValue(symbol, out var firstDay) ? firstDay : null);
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"[Yahoo {symbol}] failed: {ex.Message}");
    }

    // Be polite to Yahoo between symbols.
    await Task.Delay(500);
}

foreach (var symbol in symbols)
{
    try
    {
        anyChanged |= await UpdateSymbolAsync("Binance", symbol, binanceDir, startDate, today,
            (pair, from, to) => FetchBinanceDailyCandlesAsync(http, pair, from, to));
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"[Binance {symbol}] failed: {ex.Message}");
    }

    await Task.Delay(500);
}

foreach (var symbol in symbols)
{
    try
    {
        anyChanged |= await UpdateSymbolAsync("Coinbase", symbol, coinbaseDir, startDate, today,
            (local, from, to) => FetchCoinbaseDailyCandlesAsync(http, CoinbaseProduct(local), from, to));
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"[Coinbase {symbol}] failed: {ex.Message}");
    }

    await Task.Delay(500);
}

// FRED resets connections whose user agent has no URL in it, so this client sends a generic one with a URL.
using var fred = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
fred.DefaultRequestHeaders.UserAgent.ParseAdd("CryptoUpdater/1.0 (+https://github.com)");

foreach (var (seriesId, fileName) in new[]
    {
        (MoneySupplySeriesId, MoneySupplyFileName),
        (NationalDebtSeriesId, NationalDebtFileName),
        (ConsumerPriceSeriesId, ConsumerPriceFileName),
    })
{
    try
    {
        anyChanged |= await UpdateFredSeriesAsync(fred, outputDir, seriesId, fileName);
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"[{seriesId}] failed: {ex.Message}");
    }
}

foreach (var seriesId in exchangeRateSeries)
{
    try
    {
        anyChanged |= await UpdateFredSeriesAsync(fred, outputDir, seriesId, Path.Combine(FxSubdirectory, $"{seriesId}.txt.gz"));
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"[{seriesId}] failed: {ex.Message}");
    }
}

if (anyChanged)
{
    var stamp = runStartedUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    await File.WriteAllTextAsync(Path.Combine(outputDir, "updated.txt"), stamp + " UTC" + Environment.NewLine);
}

return failures == 0 ? 0 : 1;

// Returns true when the stored history changed. The fetch function gets the local symbol, the first and the last day.
// earliestDay, when set, is the first day the source has for the symbol: a new file starts there, and a stored file
// that starts later is extended back to it.
static async Task<bool> UpdateSymbolAsync(
    string source,
    string symbol,
    string directory,
    DateOnly startDate,
    DateOnly today,
    Func<string, DateOnly, DateOnly, Task<List<(DateOnly Date, string Line)>>> fetch,
    DateOnly? earliestDay = null)
{
    var path = Path.Combine(directory, $"{symbol}.txt.gz");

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

    // Fetch from the last stored day (it is refreshed too), or from the first day of the history for a new file.
    var fetchFrom = rows.Count > 0 ? rows.Keys.Max() : earliestDay ?? startDate;

    var before = new Dictionary<DateOnly, string>(rows);

    var fetched = await fetch(symbol, fetchFrom, today);
    var newDates = fetched.Select(f => f.Date).ToHashSet();

    // A stored file that starts after the earliest day is extended back to it. The older days are fetched once:
    // afterwards the file starts on the earliest day and nothing more is requested for them. Their large moves are
    // not checked: the early history of the altcoins has real one-day moves of over 50 % (December 2017).
    if (rows.Count > 0 && earliestDay is { } earliest && rows.Keys.Min() > earliest)
    {
        fetched.AddRange(await fetch(symbol, earliest, rows.Keys.Min().AddDays(-1)));
    }

    foreach (var (date, line) in fetched)
    {
        rows[date] = line;
    }

    // A candle is final only once its UTC day has ended. The day still open is never stored, not even as a
    // row left over from an earlier run, so no provisional price is published as a close. It is fetched again
    // on a later run, once it has closed.
    foreach (var date in rows.Keys.Where(date => date >= today).ToList())
    {
        rows.Remove(date);
    }

    // Checks before anything is written. A row that breaks the candle rules is dropped, so it never reaches the
    // committed files. Too many bad rows, or a large move on a newly fetched day, throw instead: nothing is written
    // for this symbol, the run fails, and the workflow opens no pull request.
    ValidateRows(source, symbol, rows, newDates);

    // Gaps: days with no candle between two stored days. Every gap is logged. A gap that this update creates in a file
    // that already existed throws, as the other checks do, so nothing is written. Gaps already in the stored file, and
    // all gaps of a new file, are only logged: they are facts of the source, not of this run.
    var gapsBefore = CandleRules.MissingRanges(before.Keys).ToHashSet();
    var gaps = CandleRules.MissingRanges(rows.Keys);
    foreach (var (from, to) in gaps)
    {
        Console.Error.WriteLine($"[{source} {symbol}] gap: {(to.DayNumber - from.DayNumber + 1)} missing day(s) from {from:yyyy-MM-dd} to {to:yyyy-MM-dd}.");
    }
    var newGaps = gaps.Where(gap => !gapsBefore.Contains(gap)).ToList();
    if (before.Count > 0 && newGaps.Count > 0)
    {
        var (from, to) = newGaps[0];
        throw new InvalidOperationException(
            $"{source} {symbol}: the update creates {newGaps.Count} gap(s) in the stored file, first from {from:yyyy-MM-dd} to {to:yyyy-MM-dd}. Nothing is stored.");
    }

    var changed = rows.Count != before.Count
        || rows.Any(kv => !before.TryGetValue(kv.Key, out var old) || old != kv.Value);

    // Days that were already stored and now carry different values are logged with both copies, so a revision
    // is visible in the workflow log. Only the first few are printed, to keep the log short.
    var revised = rows
        .Where(kv => before.TryGetValue(kv.Key, out var old) && old != kv.Value)
        .ToList();
    foreach (var (date, line) in revised.Take(10))
    {
        Console.WriteLine($"[{source} {symbol}] {date:yyyy-MM-dd} revised: {before[date]} -> {line}");
    }
    if (revised.Count > 10)
    {
        Console.WriteLine($"[{source} {symbol}] {revised.Count - 10} more revised day(s) not shown.");
    }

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

    Console.WriteLine($"[{source} {symbol}] {fetched.Count} candle(s) fetched, {rows.Count} total, changed: {changed} -> {path}");
    return changed;
}

// Drops the rows that break the candle rules (logged), then throws when the data looks wrong: no rows at all, more
// than 1 % of the rows invalid, or a close that moved more than CandleRules.MaxDailyMove on a newly fetched day.
static void ValidateRows(string source, string symbol, SortedDictionary<DateOnly, string> rows, HashSet<DateOnly> fetchedDates)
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

static decimal ParseDecimal(string text) => decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

// Returns true when the stored FRED series changed.
static async Task<bool> UpdateFredSeriesAsync(HttpClient http, string outputDir, string seriesId, string fileName)
{
    var path = Path.Combine(outputDir, fileName);

    // The series is short and FRED returns all of it, so the file is rebuilt from each download.
    var url = $"{FredCsvUrl}?id={Uri.EscapeDataString(seriesId)}";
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
        throw new InvalidOperationException($"FRED returned no observations for {seriesId}.");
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

    Console.WriteLine($"[{seriesId}] {rows.Count - 1} observation(s), changed: {changed} -> {path}");
    return changed;
}

// "BTCUSDT" -> "BTC-USD". Yahoo quotes these pairs in USD.
static string YahooTicker(string symbol) =>
    symbol.EndsWith("USDT", StringComparison.Ordinal)
        ? $"{symbol[..^4]}-USD"
        : throw new ArgumentException($"Unsupported symbol: {symbol}");

// Binance quotes the pair under the same name as the local symbol ("BTCUSDT"). Its daily klines come in pages of
// up to 1000 candles, oldest first. Each kline is an array: [openTime, open, high, low, close, volume, closeTime, ...],
// with the prices as strings. Returns the candles from "from" to "to", both inclusive.
static async Task<List<(DateOnly Date, string Line)>> FetchBinanceDailyCandlesAsync(
    HttpClient http, string pair, DateOnly from, DateOnly to)
{
    var result = new List<(DateOnly, string)>();
    var startMs = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeMilliseconds();

    // endTime is inclusive, so it is the last millisecond of "to".
    var endMs = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeMilliseconds() - 1;

    while (startMs <= endMs)
    {
        var url = $"{BinanceKlinesUrl}?symbol={Uri.EscapeDataString(pair)}&interval=1d"
            + $"&startTime={startMs}&endTime={endMs}&limit={BinanceMaxCandlesPerRequest}";
        using var response = await http.GetAsync(url);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var page = doc.RootElement.EnumerateArray().ToList();
        foreach (var kline in page)
        {
            var openMs = kline[0].GetInt64();
            var date = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeMilliseconds(openMs).UtcDateTime);

            var line = string.Join(';',
                date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                FormatDecimalText(kline[1].GetString()),
                FormatDecimalText(kline[2].GetString()),
                FormatDecimalText(kline[3].GetString()),
                FormatDecimalText(kline[4].GetString()),
                FormatDecimalText(kline[5].GetString()));

            result.Add((date, line));
        }

        // A short page is the last one.
        if (page.Count < BinanceMaxCandlesPerRequest)
        {
            break;
        }

        startMs = page[^1][0].GetInt64() + MillisecondsPerDay;
    }

    return result;
}

// "BTCUSDT" -> "BTC-USD". Coinbase quotes the pair in USD.
static string CoinbaseProduct(string symbol) =>
    symbol.EndsWith("USDT", StringComparison.Ordinal)
        ? $"{symbol[..^4]}-USD"
        : throw new ArgumentException($"Unsupported symbol: {symbol}");

// Coinbase returns the daily candles of a product as [time, low, high, open, close, volume] arrays, newest first,
// with the time as Unix seconds at the start of the UTC day. At most 300 come back per request, so the range is
// walked backwards in windows of 299 days: with the boundary candle the window still fits in one request.
// Products that did not trade yet return an empty array for the older windows.
static async Task<List<(DateOnly Date, string Line)>> FetchCoinbaseDailyCandlesAsync(
    HttpClient http, string product, DateOnly from, DateOnly to)
{
    var result = new List<(DateOnly, string)>();
    var windowEnd = to;
    var isFirstRequest = true;

    while (windowEnd >= from)
    {
        var windowStart = windowEnd.AddDays(-(CoinbaseMaxCandlesPerRequest - 2));
        if (windowStart < from)
        {
            windowStart = from;
        }

        if (!isFirstRequest)
        {
            await Task.Delay(CoinbaseDelayMilliseconds);
        }
        isFirstRequest = false;

        // The end is the day after the window, so the candle of its last day is included and the filter below drops it.
        var url = $"{CoinbaseProductsUrl}/{Uri.EscapeDataString(product)}/candles?granularity={CoinbaseDailyGranularitySeconds}"
            + $"&start={windowStart:yyyy-MM-dd}T00:00:00Z&end={windowEnd.AddDays(1):yyyy-MM-dd}T00:00:00Z";
        using var response = await http.GetAsync(url);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        foreach (var candle in doc.RootElement.EnumerateArray())
        {
            var date = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(candle[0].GetInt64()).UtcDateTime);
            if (date < from || date > to)
            {
                continue;
            }

            var line = string.Join(';',
                date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                FormatDecimalText(candle[3].GetRawText()),
                FormatDecimalText(candle[2].GetRawText()),
                FormatDecimalText(candle[1].GetRawText()),
                FormatDecimalText(candle[4].GetRawText()),
                FormatDecimalText(candle[5].GetRawText()));

            result.Add((date, line));
        }

        windowEnd = windowStart.AddDays(-1);
    }

    return result;
}

// Binance and Coinbase send prices as decimal text, such as "59923.10000000" or a JSON number. A decimal keeps its
// trailing zeros, so the value is formatted with optional digits: "59923.1". The format never uses an exponent.
static string FormatDecimalText(string? text) =>
    decimal.Parse(text ?? throw new InvalidOperationException("A candle has no value."),
        NumberStyles.Float, CultureInfo.InvariantCulture).ToString("0.############################", CultureInfo.InvariantCulture);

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
