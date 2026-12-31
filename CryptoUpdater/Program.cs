using CryptoDashboard.DataFeeds;
using CryptoDashboard.Domain.RiskFree;
using CryptoUpdater;
using CryptoUpdater.Market;
using CryptoUpdater.Quantum;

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
// The stock market: the 20 largest of a list of large US-listed, Swiss and Hungarian (BUX) companies by market capitalization, in US dollars, from Yahoo Finance.
// They are written to the "stocks" subdirectory: StockFundamentals.txt.gz (the company list, in rank order, with the
// market capitalization, the valuation and the financial figures) and one candle file per company, e.g. stocks/AAPL.txt.gz,
// in the same format as the coin files. The list is taken once per trading session, when the newest candle is new (see
// StockUpdater). A stock market is closed on weekends and holidays, so its candles have gaps and the gaps are not checked.
// The candle files have the same format as the coin files: Date;Open;High;Low;Close;Volume.
//
// The commodity futures (the most common commodities, see CryptoDashboard.Domain.Commodities.CommodityCatalog): the daily candles
// of the front-month Yahoo Finance futures contracts (CL=F, BZ=F, NG=F, GC=F, SI=F, HG=F, PL=F, PA=F, ZC=F, ZW=F), one file per
// commodity in the "commodities" subdirectory, e.g. commodities/GOLD.txt.gz, in the same format as the coin files. The contract
// rolls at expiry, so the series can jump there.
//
// The Bitcoin network figures from blockchain.info, written to network/BitcoinNetwork.txt.gz, one row per day. The whole history
// is downloaded on every run. Each column is a blockchain.info chart: hash rate (TH/s), difficulty, the number of transactions,
// the fees in USD and the number of unique addresses. A day a chart does not have is an empty cell:
//
//   Date;HashRateThs;Difficulty;Transactions;FeesUsd;UniqueAddresses
//   2026-12-03;973675386.6;145088938867953.84;515720;200969.45;607903
//
// The stock market indices of the world: the daily candles of the major indices (see CryptoDashboard.Domain.StockIndices.StockIndexCatalog),
// from Yahoo Finance, one file per index in the "indices" subdirectory, e.g. indices/GSPC.txt.gz, in the same format as the coin files.
// The levels are in each index's own currency and are not converted:
//
//   Date;Open;High;Low;Close;Volume
//   2020-01-02;3244.67;3258.14;3235.53;3257.85;3459930000
//
// The largest holder of each coin: the account with the largest balance, from the source that covers the coin. XRP is read
// from XRPScan (the largest account of its balance list) and ETH from the Blockscout explorer (the largest address by balance).
// Coins without a free source that needs no key are not covered. They are written to the "holders" subdirectory as
// LargestHolders.txt.gz, one row per coin, and the rows are dated by the run's UTC day:
//
//   Symbol;Source;Address;Balance;Label;Contract;AsOf
//   XRP;XRPScan;rDdXiA3M4mYTQ4cFpWkVXfc2UaAXCFWeCK;215496013;Ripple;false;2026-12-04
//
// The US Treasury's daily par yields at constant maturities of 1, 5, 10 and 20 years (FRED series DGS1, DGS5, DGS10 and
// DGS20, percent per year, published by the US Treasury) are written the same way to USDYield1Y.txt.gz, USDYield5Y.txt.gz,
// USDYield10Y.txt.gz and USDYield20Y.txt.gz. They are the risk-free benchmarks. Days without a yield (weekends and
// holidays) are not stored:
//
//   Date;Value
//   2026-11-30;4.93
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
//             BTCUSDT and ETHUSDT start earlier, on their first trade day (see YahooCandleSource), and are
//             extended back to it on the next run.
//   --archive-only  Downloads nothing. Only rebuilds the datafeed archive from the files already in the output directory.
//
// The datafeed archive: after every run, the files of the output directory are imported into an in-memory database
// (CryptoDashboard.DataFeeds), the database is backed up to XML, and the XML is zipped into DataFeeds.zip in the output
// directory. The web app embeds that archive and restores the database from it; it reads every datafeed from the database.
//
// The Säule 3a account rates of the Swiss providers, from VermögensZentrum's comparison: one row per provider in
// pillar3a/AccountRates.txt.gz, with the provider, the rate in percent per year and the day of the rates:
//
//   Provider;RatePercent;AsOf
//   Tellco;0.65;2026-11-01
//
// The mortgage interest rates of the Swiss providers, from VermögensZentrum's comparison: one row per provider in
// mortgages/MortgageOfferings.txt.gz. Each fixed term of 1 to 15 years has a column, and a provider that does not offer a
// term has an empty cell. The rates are in percent per year, with the variable rate in its own column:
//
//   Provider;Fixed1Y;...;Fixed15Y;Variable;AsOf
//   acrevis Bank;;1.85;1.90;...;2.10;;2.75;2026-12-04
//
// The SARON mortgage rates that bonus.ch lists (the ten best): one row per offer in mortgages/SaronMortgageOfferings.txt.gz:
//
//   Provider;Product;RatePercent;AsOf
//   PostFinance;SARON 3 Jahre;1.000;2026-12-07
//
// The market sources (CryptoUpdater/Market, see MarketDataUpdater). Each is one file, gzip-compressed, with a header line:
//   network/BitcoinMempool.txt.gz   mempool.space: one snapshot a day of the fee tiers, the mempool and the Lightning Network.
//     Date;FastestFeeSatVb;HalfHourFeeSatVb;HourFeeSatVb;EconomyFeeSatVb;MempoolTransactions;MempoolVsizeMvb;LightningNodes;LightningChannels;LightningCapacityBtc
//   network/Ethereum.txt.gz         Blockscout: the daily transactions, and the gas prices and base fee of the day of the run.
//     Date;Transactions;GasSlowGwei;GasAverageGwei;GasFastGwei;BaseFeeGwei
//   supply/CoinSupply.txt.gz        CoinGecko: the circulating, total and maximum supply of each coin, one row a coin and day.
//     Date;Symbol;CirculatingSupply;TotalSupply;MaxSupply
//   derivatives/Derivatives.txt.gz  Binance futures: the daily average funding rate, the open interest in USD and the long/short ratio.
//     Date;Symbol;FundingRate;OpenInterestUsd;LongShortRatio
//   sentiment/FearGreed.txt.gz      alternative.me: the Crypto Fear and Greed Index, the whole history.
//   mining/MiningPools.txt.gz       mempool.space: the blocks each mining pool found in the last seven days, one snapshot a day.
//     Date;Pool;Blocks
//   mining/DifficultyAdjustment.txt.gz  mempool.space: the difficulty adjustment in progress and the expected change.
//     Date;ProgressPercent;EstimatedChangePercent;RemainingBlocks;EstimatedRetargetDate;PreviousChangePercent
//   etf/SpotBitcoinEtfHoldings.txt.gz  issuers' holdings files (iShares IBIT): the shares outstanding and the bitcoin held, per report day.
//     Date;Ticker;SharesOutstanding;BitcoinHeld
//     Date;Value
//   stablecoins/TotalStablecoins.txt.gz  DefiLlama: the total value of the stablecoins by day, in US dollars.
//     Date;TotalUsd
//   stablecoins/TopStablecoins.txt.gz    DefiLlama: the ten largest stablecoins at each run, with their price.
//     Date;Symbol;Name;CirculatingUsd;Price
//   security/Hacks.txt.gz           DefiLlama: the known hacks and exploits, the whole list, newest first.
//     Date;Name;Classification;Technique;AmountUsd;Chains;ReturnedUsd
//
// The quantum readiness of the coins, in quantum/QuantumReadiness.txt.gz: one row per coin, written on every run. The stage, the
// problems, the solutions, the timeline and the sources are the catalog's assessment (CryptoUpdater/Quantum/QuantumReadinessCatalog.cs);
// the market capitalization and its rank are CoinGecko's. The lists are separated by " | ":
//   Date;ReviewedOn;Symbol;Name;Stage;Signatures;Problems;Solutions;Timeline;Sources;MarketCapUsd;MarketCapRank
//   2026-12-18;2026-12-18;BTCUSDT;Bitcoin;Proposed;ECDSA and Schnorr signatures on secp256k1;...;1234567890;1
//
// The code is split by responsibility: UpdaterOptions (arguments), UpdateRunner (the run and its failure handling),
// Candles/ (one ICandleSource per provider), History/ (reading, checking and writing a coin's history file),
// Fred/ (the FRED series), Market/ (the mempool, mining, ETF holdings, Ethereum, supply, derivatives, sentiment, stablecoin and security sources), Stocks/ (the stock market: the company list, its quotes and its candles), Holders/ (the largest
// holder of each coin, one IHolderSource per coin) and GzipFile (the compressed files).

if (!UpdaterOptions.TryParse(args, out var options, out var error))
{
    Console.Error.WriteLine(error);
    return 1;
}

// Yahoo rejects requests without a browser-like user agent.
using var http = new HttpClient(new RetryHandler(new HttpClientHandler())) { Timeout = RetryHandler.ClientTimeout };
http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; CryptoUpdater/1.0)");

// FRED resets connections whose user agent has no URL in it, so this client sends a generic one with a URL.
using var fred = new HttpClient(new RetryHandler(new HttpClientHandler())) { Timeout = RetryHandler.ClientTimeout };
fred.DefaultRequestHeaders.UserAgent.ParseAdd("CryptoUpdater/1.0 (+https://github.com)");

// Local symbol (used for file names). Yahoo maps it to a ticker, Binance uses it as is, Coinbase maps it to a product
// (Coinbase does not list TRX, so TRXUSDT is skipped there; see ICandleSource.Lists).
string[] symbols = ["BTCUSDT", "ETHUSDT", "SOLUSDT", "XRPUSDT", "ADAUSDT", "DOGEUSDT", "BCHUSDT", "DOTUSDT", "TRXUSDT", "LTCUSDT"];

var outputDir = options.OutputDirectory;

if (options.ArchiveOnly)
{
    try
    {
        var written = DataFeedArchive.Write(outputDir, Path.Combine(outputDir, DataFeedArchive.FileName));
        Console.WriteLine(written
            ? $"Wrote {DataFeedArchive.FileName} from the files in {Path.GetFullPath(outputDir)}."
            : $"{DataFeedArchive.FileName} already holds these files.");
        return 0;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"[archive] failed: {ex.Message}");
        return 1;
    }
}
List<CandleTarget> candleTargets =
[
    new(new YahooCandleSource(http), outputDir),
    new(new BinanceCandleSource(http), Path.Combine(outputDir, "binance")),
    new(new CoinbaseCandleSource(http), Path.Combine(outputDir, "coinbase")),
];

// FRED series ids and the file names they are written to.
List<FredTarget> fredTargets =
[
    new("M2SL", "USDM2.txt.gz"),
    new("GFDEBTN", "USDDebt.txt.gz"),
    new("CPIAUCSL", "USDCPI.txt.gz"),
];

// The US Treasury constant maturity yields, the risk-free benchmarks, by maturity in years.
foreach (var years in new[] { 1, 5, 10, 20 })
{
    fredTargets.Add(new FredTarget($"DGS{years}", $"USDYield{years}Y.txt.gz"));
}

// The 10-year government bond yield of each country on the risk-free rate page (OECD series, see RiskFreeCountries).
foreach (var country in RiskFreeCountries.All)
{
    fredTargets.Add(new FredTarget(country.SeriesId, country.FileName));
}

// FRED's daily exchange rate series (H.10). Each is stored in the "fx" subdirectory under the series id.
string[] exchangeRateSeries = ["DEXUSEU", "DEXUSUK", "DEXUSAL", "DEXJPUS", "DEXCAUS", "DEXSZUS", "DEXCHUS", "DEXINUS", "DEXKOUS", "DEXMXUS", "DEXHUUS"];
foreach (var seriesId in exchangeRateSeries)
{
    fredTargets.Add(new FredTarget(seriesId, Path.Combine("fx", $"{seriesId}.txt.gz")));
}

// Yahoo's quote API needs a cookie and a crumb, so this client keeps its cookies.
using var quotes = new HttpClient(new RetryHandler(new HttpClientHandler { CookieContainer = new System.Net.CookieContainer() }))
{
    Timeout = RetryHandler.ClientTimeout,
};
quotes.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; CryptoUpdater/1.0)");

var stockIndexUpdater = new StockIndexUpdater(
    Path.Combine(outputDir, "indices"),
    new SymbolHistoryUpdater(),
    new YahooIndexCandleSource(http));

var stockUpdater = new StockUpdater(
    Path.Combine(outputDir, "stocks"),
    Path.Combine(outputDir, "fx"),
    new YahooQuoteClient(quotes),
    new YahooStockCandleSource(http),
    new SymbolHistoryUpdater());

// The largest holder of each coin, from the source that covers it (see the holder source classes).
var holderUpdater = new LargestHolderUpdater(
    Path.Combine(outputDir, "holders", LargestHolderFile.FileName),
    [new XrpScanHolderSource(http), new BlockscoutHolderSource(http)]);

// The commodity futures: one candle file per series, in the "commodities" subdirectory.
var commodityUpdater = new CommodityUpdater(
    Path.Combine(outputDir, "commodities"),
    new SymbolHistoryUpdater(),
    new YahooCommodityCandleSource(http));

// The Bitcoin network figures from blockchain.info, in network/BitcoinNetwork.txt.gz.
var networkUpdater = new BitcoinNetworkUpdater(http);

// The companies that hold bitcoin: the holdings from CoinGecko, the stock figures from Yahoo Finance, in treasuries/.
var treasuryUpdater = new BitcoinTreasuryUpdater(
    Path.Combine(outputDir, "treasuries", "BitcoinTreasuryCompanies.txt.gz"),
    Path.Combine(outputDir, "fx"),
    new YahooQuoteClient(quotes),
    http);

// The quantum readiness of the coins: the catalog's assessment with CoinGecko's market figures, in quantum/.
var quantumUpdater = new QuantumReadinessUpdater(Path.Combine(outputDir, "quantum", "QuantumReadiness.txt.gz"), http);

var runner = new UpdateRunner(outputDir, options.StartDate, new SymbolHistoryUpdater(), new FredSeriesUpdater(fred), stockUpdater, stockIndexUpdater, commodityUpdater, networkUpdater, holderUpdater, new Pillar3aRatesUpdater(http), new MortgageOfferingsUpdater(http), new SaronMortgageOfferingsUpdater(http), new MarketDataUpdater(outputDir, http), treasuryUpdater, quantumUpdater);
return await runner.RunAsync(symbols, candleTargets, fredTargets);
