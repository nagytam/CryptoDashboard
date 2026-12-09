namespace CryptoUpdater.Market;

/// <summary>
/// Runs the market sources of the mempool, mining, Ethereum, Solana, chain value, supply, derivatives (funding, ratios and liquidations), options, ETF (prices, volume and holdings), sentiment, stablecoins and security pages. Each source
/// writes its own file under the output directory; a failed source is logged and counted, and it keeps its stored file.
/// </summary>
internal sealed class MarketDataUpdater(string outputDirectory, HttpClient http)
{
    private readonly MempoolUpdater _mempool = new(http);
    private readonly EthereumUpdater _ethereum = new(http);
    private readonly SupplyUpdater _supply = new(http);
    private readonly DerivativesUpdater _derivatives = new(http);
    private readonly DerivativeRatiosUpdater _ratios = new(http);
    private readonly LiquidationsUpdater _liquidations = new(http);
    private readonly SentimentUpdater _sentiment = new(http);
    private readonly StablecoinUpdater _stablecoins = new(http);
    private readonly SecurityUpdater _security = new(http);
    private readonly OptionsUpdater _options = new(http);
    private readonly SolanaUpdater _solana = new(http);
    private readonly ChainTvlUpdater _chains = new(http);
    private readonly EtfUpdater _etf = new(http);
    private readonly EtfHoldingsUpdater _etfHoldings = new(http);
    private readonly MiningUpdater _mining = new(http);

    /// <summary>Returns whether any file changed, and how many sources failed.</summary>
    public async Task<(bool Changed, int Failures)> UpdateAsync(DateOnly today)
    {
        var changed = false;
        var failures = 0;

        void Add((bool Changed, int Failures) item)
        {
            changed |= item.Changed;
            failures += item.Failures;
        }

        Add(await Run("mempool", () => _mempool.UpdateAsync(Path.Combine(outputDirectory, "network", "BitcoinMempool.txt.gz"), today)));
        Add(await Run("ethereum", () => _ethereum.UpdateAsync(Path.Combine(outputDirectory, "network", "Ethereum.txt.gz"), today)));
        Add(await Run("supply", () => _supply.UpdateAsync(Path.Combine(outputDirectory, "supply", "CoinSupply.txt.gz"), today)));
        Add(await RunCounted("derivatives", () => _derivatives.UpdateAsync(Path.Combine(outputDirectory, "derivatives", "Derivatives.txt.gz"), today)));
        Add(await RunCounted("derivatives ratios", () => _ratios.UpdateAsync(Path.Combine(outputDirectory, "derivatives", "LongShortRatios.txt.gz"), today)));
        Add(await RunCounted("liquidations", () => _liquidations.UpdateAsync(Path.Combine(outputDirectory, "derivatives", "Liquidations.txt.gz"), today, DateTime.UtcNow)));
        Add(await Run("sentiment", () => _sentiment.UpdateAsync(Path.Combine(outputDirectory, "sentiment", "FearGreed.txt.gz"))));
        Add(await Run("stablecoins", () => _stablecoins.UpdateAsync(
            Path.Combine(outputDirectory, "stablecoins", "TotalStablecoins.txt.gz"),
            Path.Combine(outputDirectory, "stablecoins", "TopStablecoins.txt.gz"),
            today)));
        Add(await Run("security", () => _security.UpdateAsync(Path.Combine(outputDirectory, "security", "Hacks.txt.gz"))));
        Add(await RunCounted("options", () => _options.UpdateAsync(Path.Combine(outputDirectory, "options", "Options.txt.gz"), today)));
        Add(await Run("solana", () => _solana.UpdateAsync(Path.Combine(outputDirectory, "network", "Solana.txt.gz"), today)));
        Add(await RunCounted("chains", () => _chains.UpdateAsync(Path.Combine(outputDirectory, "chains", "ChainTvl.txt.gz"), today)));
        Add(await RunCounted("etf", () => _etf.UpdateAsync(Path.Combine(outputDirectory, "etf", "SpotBitcoinEtfs.txt.gz"), today)));
        Add(await RunCounted("etf holdings", () => _etfHoldings.UpdateAsync(Path.Combine(outputDirectory, "etf", "SpotBitcoinEtfHoldings.txt.gz"))));
        Add(await Run("mining", () => _mining.UpdateAsync(
            Path.Combine(outputDirectory, "mining", "MiningPools.txt.gz"),
            Path.Combine(outputDirectory, "mining", "DifficultyAdjustment.txt.gz"),
            today)));

        return (changed, failures);
    }

    // A source that returns one changed flag: a failure is counted and keeps its stored file.
    private static async Task<(bool, int)> Run(string name, Func<Task<bool>> update)
    {
        try
        {
            return (await update(), 0);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[{name}] failed: {ex.Message}");
            return (false, 1);
        }
    }

    // A source that reports its own failures per market: the count it returns is added as it is.
    private static async Task<(bool, int)> RunCounted(string name, Func<Task<(bool Changed, int Failures)>> update)
    {
        try
        {
            return await update();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[{name}] failed: {ex.Message}");
            return (false, 1);
        }
    }
}
