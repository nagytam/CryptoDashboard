using CryptoDashboard.Domain.Stocks;

namespace CryptoUpdater;

/// <summary>
/// Keeps the stock market files up to date: the company list (StockFundamentals.txt.gz) and one candle file per company.
/// <para>
/// The list is taken once per trading session, not on every run. The hourly run refreshes the candles of the listed
/// companies. When a new session has closed, that is when the newest candle of the list is later than the day the list
/// was taken for, the candidates are ranked again by market capitalization, the top companies are kept, and the list is
/// written with the new day. So the list changes once a day at most, and a run without a new session writes nothing.
/// </para>
/// <para>
/// The candidates are US and Swiss companies. Every figure and every candle is stored in US dollars: a Swiss company is
/// converted at the exchange rates in <paramref name="fxDirectory"/>, so the companies can be ranked against each other.
/// </para>
/// </summary>
internal sealed class StockUpdater(
    string directory,
    string fxDirectory,
    YahooQuoteClient quotes,
    ICandleSource candleSource,
    SymbolHistoryUpdater historyUpdater)
{
    // Yahoo is polite: a short pause after each candidate.
    private const int DelayBetweenQuotesMilliseconds = 500;

    /// <summary>Returns true when any stored stock file changed.</summary>
    /// <param name="startDate">The first day to download for a company whose candle file does not exist yet.</param>
    /// <param name="today">The current UTC day, which has not ended and is never stored.</param>
    public async Task<bool> UpdateAsync(DateOnly startDate, DateOnly today)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, StockFundamentalsFile.FileName);
        var (storedAsOf, storedSymbols) = StockFundamentalsFile.ReadSnapshot(path);
        var rates = FxRates.Load(fxDirectory);
        var changed = false;

        if (storedSymbols.Count > 0)
        {
            changed |= await UpdateCandlesAsync(storedSymbols, startDate, today, rates);
        }

        var newest = NewestCandle(storedSymbols);
        var due = storedSymbols.Count == 0 || storedAsOf is null || newest is null || newest > storedAsOf;
        if (!due)
        {
            return changed;
        }

        var ranked = await RankAsync(today, rates);
        var symbols = ranked.Select(company => company.Symbol).ToList();
        changed |= await UpdateCandlesAsync(symbols, startDate, today, rates);

        // The list is dated by the last closed session that every listed company has a candle for.
        var asOf = NewestCandle(symbols) ?? throw new InvalidOperationException("No company has a candle, so the company list is not stored.");
        var lines = StockFundamentalsFile.Lines(ranked.Select(company => company with { AsOf = asOf }));
        if (!File.Exists(path) || !GzipFile.ReadLines(path).SequenceEqual(lines))
        {
            await GzipFile.WriteLinesAsync(path, lines);
            changed = true;
        }

        Console.WriteLine($"[stocks] company list as of {asOf:yyyy-MM-dd}: {string.Join(", ", symbols)} -> {path}");
        return changed;
    }

    /// <summary>
    /// The candidates with the largest market capitalization, ranked 1 to <see cref="StockUniverse.TopCount"/>. A candidate
    /// Yahoo cannot quote is logged and left out. Fewer than the top count quoted is a failure, because the list would be short.
    /// </summary>
    private async Task<List<StockFundamentals>> RankAsync(DateOnly today, FxRates rates)
    {
        var quoted = new List<StockFundamentals>();
        foreach (var symbol in StockUniverse.Candidates)
        {
            if (!rates.Supports(StockUniverse.CurrencyOf(symbol)))
            {
                Console.Error.WriteLine($"[stocks {symbol}] skipped: no exchange rate for {StockUniverse.CurrencyOf(symbol)} yet.");
                continue;
            }

            try
            {
                var company = await quotes.FetchFundamentalsAsync(symbol, today, rates);
                if (company.MarketCap is null)
                {
                    Console.Error.WriteLine($"[stocks {symbol}] skipped: no market capitalization.");
                }
                else
                {
                    quoted.Add(company);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[stocks {symbol}] skipped: {ex.Message}");
            }

            await Task.Delay(DelayBetweenQuotesMilliseconds);
        }

        if (quoted.Count < StockUniverse.TopCount)
        {
            throw new InvalidOperationException(
                $"Only {quoted.Count} of {StockUniverse.Candidates.Length} candidate companies could be quoted; {StockUniverse.TopCount} are needed.");
        }

        return quoted
            .OrderByDescending(company => company.MarketCap)
            .Take(StockUniverse.TopCount)
            .Select((company, index) => company with { Rank = index + 1 })
            .ToList();
    }

    private async Task<bool> UpdateCandlesAsync(IEnumerable<string> symbols, DateOnly startDate, DateOnly today, FxRates rates)
    {
        var changed = false;
        foreach (var symbol in symbols)
        {
            var currency = StockUniverse.CurrencyOf(symbol);
            if (!rates.Supports(currency))
            {
                Console.Error.WriteLine($"[stocks {symbol}] skipped: no exchange rate for {currency} yet.");
                continue;
            }

            var source = currency == "USD"
                ? candleSource
                : new CurrencyConvertedCandleSource(candleSource, currency, rates);
            changed |= await historyUpdater.UpdateAsync(source, symbol, directory, startDate, today);
        }

        return changed;
    }

    /// <summary>The newest candle date over the given companies' stored files, or null when none has a candle.</summary>
    private DateOnly? NewestCandle(IEnumerable<string> symbols)
    {
        DateOnly? newest = null;
        foreach (var symbol in symbols)
        {
            var rows = CandleHistoryFile.Read(Path.Combine(directory, $"{symbol}.txt.gz"));
            if (rows.Count > 0)
            {
                var last = rows.Keys.Max();
                if (newest is null || last < newest)
                {
                    // The list is dated by the day that all of its companies have, so the oldest of the newest candles counts.
                    newest = last;
                }
            }
            else
            {
                return null;
            }
        }

        return newest;
    }
}
