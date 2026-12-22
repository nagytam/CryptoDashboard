using System.Globalization;
using CryptoDashboard.DataFeeds;
using CryptoUpdater.Market;
using CryptoUpdater.Quantum;

namespace CryptoUpdater;

/// <summary>A candle source and the directory its history files are written to.</summary>
internal sealed record CandleTarget(ICandleSource Source, string Directory);

/// <summary>A FRED series and the file it is written to, relative to the output directory.</summary>
internal sealed record FredTarget(string SeriesId, string FileName);

/// <summary>
/// Runs one update: every coin from each candle source, the stock market, the stock indices, the largest holders, the Säule 3a account rates, the mortgage rates, the SARON mortgage rates, the quantum readiness of the coins, then every FRED series. A failure in one item is logged and the
/// run goes on with the next one. When any stored data changed, the UTC time of the run is written to updated.txt.
/// </summary>
internal sealed class UpdateRunner(
    string outputDirectory,
    DateOnly startDate,
    SymbolHistoryUpdater symbolUpdater,
    FredSeriesUpdater fredUpdater,
    StockUpdater stockUpdater,
    StockIndexUpdater indexUpdater,
    CommodityUpdater commodityUpdater,
    BitcoinNetworkUpdater networkUpdater,
    LargestHolderUpdater holderUpdater,
    Pillar3aRatesUpdater pillar3aUpdater,
    MortgageOfferingsUpdater mortgageUpdater,
    SaronMortgageOfferingsUpdater saronUpdater,
    MarketDataUpdater marketUpdater,
    BitcoinTreasuryUpdater treasuryUpdater,
    QuantumReadinessUpdater quantumUpdater)
{
    private const string UpdatedFileName = "updated.txt";
    private const string Pillar3aDirectoryName = "pillar3a";
    private const string MortgagesDirectoryName = "mortgages";
    private const string NetworkFileName = "network/BitcoinNetwork.txt.gz";

    // The sources are polite: a short pause after each symbol.
    private const int DelayBetweenSymbolsMilliseconds = 500;

    /// <summary>Returns the process exit code: 0 when every item succeeded, 1 otherwise.</summary>
    public async Task<int> RunAsync(IReadOnlyList<string> symbols, IReadOnlyList<CandleTarget> candleTargets, IReadOnlyList<FredTarget> fredTargets)
    {
        Directory.CreateDirectory(outputDirectory);
        Directory.CreateDirectory(Path.Combine(outputDirectory, Pillar3aDirectoryName));
        Directory.CreateDirectory(Path.Combine(outputDirectory, MortgagesDirectoryName));
        foreach (var target in candleTargets)
        {
            Directory.CreateDirectory(target.Directory);
        }

        foreach (var target in fredTargets)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(outputDirectory, target.FileName))!);
        }

        var runStartedUtc = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(runStartedUtc);
        var failures = 0;
        var anyChanged = false;

        foreach (var target in candleTargets)
        {
            foreach (var symbol in symbols)
            {
                if (!target.Source.Lists(symbol))
                {
                    continue;
                }

                try
                {
                    anyChanged |= await symbolUpdater.UpdateAsync(target.Source, symbol, target.Directory, startDate, today);
                }
                catch (Exception ex)
                {
                    failures++;
                    Console.Error.WriteLine($"[{target.Source.Name} {symbol}] failed: {ex.Message}");
                }

                await Task.Delay(DelayBetweenSymbolsMilliseconds);
            }
        }

        // The stock market: the company list and the candles of its companies. A failure leaves the stored stock files as they were.
        try
        {
            anyChanged |= await stockUpdater.UpdateAsync(startDate, today);
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"[stocks] failed: {ex.Message}");
        }

        // The stock indices: one candle file per index. A failed index is counted, and it keeps its stored file.
        try
        {
            var (changed, indexFailures) = await indexUpdater.UpdateAsync(startDate, today);
            anyChanged |= changed;
            failures += indexFailures;
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"[indices] failed: {ex.Message}");
        }

        // The commodities: one candle file per futures series. A failed series is counted, and it keeps its stored file.
        try
        {
            var (changed, commodityFailures) = await commodityUpdater.UpdateAsync(startDate, today);
            anyChanged |= changed;
            failures += commodityFailures;
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"[commodities] failed: {ex.Message}");
        }

        // The Bitcoin network figures. A failure leaves the stored file as it was.
        try
        {
            anyChanged |= await networkUpdater.UpdateAsync(Path.Combine(outputDirectory, NetworkFileName), today);
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"[network] failed: {ex.Message}");
        }

        // The companies that hold bitcoin: their holdings and stock figures. A failed company list is counted, and the file keeps its rows.
        try
        {
            var (changed, treasuryFailures) = await treasuryUpdater.UpdateAsync(today);
            anyChanged |= changed;
            failures += treasuryFailures;
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"[treasuries] failed: {ex.Message}");
        }

        // The quantum readiness of the coins: the catalog's assessment with the market figures. A failed market source keeps its stored figures.
        try
        {
            var (changed, quantumFailures) = await quantumUpdater.UpdateAsync(today);
            anyChanged |= changed;
            failures += quantumFailures;
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"[quantum] failed: {ex.Message}");
        }

        // The largest holder of each coin. A failed source is counted, and the coin keeps its stored row.
        try
        {
            var (changed, holderFailures) = await holderUpdater.UpdateAsync(today);
            anyChanged |= changed;
            failures += holderFailures;
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"[holders] failed: {ex.Message}");
        }

        // The Säule 3a account rates of the providers. A failure leaves the stored file as it was.
        try
        {
            anyChanged |= await pillar3aUpdater.UpdateAsync(Path.Combine(outputDirectory, Pillar3aDirectoryName));
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"[pillar3a] failed: {ex.Message}");
        }

        // The mortgage rates of the providers. A failure leaves the stored file as it was.
        try
        {
            anyChanged |= await mortgageUpdater.UpdateAsync(Path.Combine(outputDirectory, MortgagesDirectoryName));
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"[mortgages] failed: {ex.Message}");
        }

        // The SARON mortgage rates that bonus.ch lists. A failure leaves the stored file as it was.
        try
        {
            anyChanged |= await saronUpdater.UpdateAsync(Path.Combine(outputDirectory, MortgagesDirectoryName));
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"[saron] failed: {ex.Message}");
        }

        // The mempool, Ethereum, supply, derivatives, sentiment, stablecoin and security figures. A failed source keeps its stored file.
        try
        {
            var (changed, marketFailures) = await marketUpdater.UpdateAsync(today);
            anyChanged |= changed;
            failures += marketFailures;
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"[market] failed: {ex.Message}");
        }

        foreach (var target in fredTargets)
        {
            try
            {
                anyChanged |= await fredUpdater.UpdateAsync(outputDirectory, target.SeriesId, target.FileName);
            }
            catch (FredSeriesWithdrawnException ex)
            {
                // The series is gone from FRED, so there is nothing to download. The stored rows are kept.
                Console.Error.WriteLine($"[{target.SeriesId}] {ex.Message} Skipped; the stored rows are kept.");
            }
            catch (Exception ex)
            {
                failures++;
                Console.Error.WriteLine($"[{target.SeriesId}] failed: {ex.Message}");
            }
        }

        if (anyChanged)
        {
            var stamp = runStartedUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            await File.WriteAllTextAsync(Path.Combine(outputDirectory, UpdatedFileName), stamp + " UTC" + Environment.NewLine);
        }

        // The datafeed archive is written last, so it holds every file of this run (including updated.txt).
        try
        {
            DataFeedArchive.Write(outputDirectory, Path.Combine(outputDirectory, DataFeedArchive.FileName));
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"[archive] failed: {ex.Message}");
        }

        return failures == 0 ? 0 : 1;
    }
}
