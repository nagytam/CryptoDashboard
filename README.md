# CryptoDashboard

A Blazor WebAssembly dashboard that shows the latest daily prices of a few cryptocurrencies.
The site is static and is deployed to GitHub Pages: **https://nagytam.github.io/CryptoDashboard/**

## Architecture

The app follows Clean Architecture. Dependencies point inwards only: each layer knows the layers
inside it, never the ones outside it.

- `CryptoDashboard.Domain/` – the rules: daily candles, coin history, trade simulation and the
  trading strategies. No dependencies.
- `CryptoDashboard.Application/` – the use cases and the ports they need. Ports are interfaces the
  application defines and the outer layers implement, such as `IPriceHistory`. It also holds the price
  tools of the assistant (`IAiTool`, registered in `DependencyInjection.cs`). It depends only on the Domain.
- `CryptoDashboard.Infrastructure/` – the adapters for the ports: the datafeeds, read from the datafeed database
  restored from `Data/DataFeeds.zip`, the ML.NET price forecaster, and the
  mempool.space WebSocket that streams new Bitcoin blocks for the Block explorer page. It depends on the Application and on
  `CryptoDashboard.DataFeeds`.
- `CryptoDashboard.DataFeeds/` – the datafeed database: an in-memory relational database (TNagy.EntityFrameworkCore.RelationalInMemory)
  that holds every datafeed file, and the zip archive of its XML backup. It references no project.
- `CryptoDashboard.Presentation/` – the Blazor UI as a Razor Class Library: pages, layout,
  components, charts and the static assets they use. It depends only on the Application, and on the
  NuGet package `TNagy.Blazor.BrowserAI` for the AI interface.
- `CryptoDashboard/` – the Blazor WebAssembly host and the composition root (`Program.cs`), which
  wires the adapters to the ports and hosts the UI. It is the only project that knows every layer.
- `CryptoUpdater/` – a console app that downloads daily candles from three daily sources and writes
  one gzip-compressed (highest level) history file per coin and source into `CryptoDashboard.Infrastructure/Data/`:
  Yahoo Finance to `BTCUSDT.txt.gz`, ..., Binance Daily (public market data API) to `binance/BTCUSDT.txt.gz`, ...
  and Coinbase Daily (Coinbase Exchange market data API, USD pairs) to `coinbase/BTCUSDT.txt.gz`, ...
  Re-running it fetches the last stored day again, together with any newer days, and it logs every stored day whose values changed.
  It also keeps the stock market up to date: the 20 largest companies by market capitalization of a fixed list of large
  US-listed companies, of the Swiss Market Index companies and of the BUX companies of the Budapest Stock Exchange, from Yahoo Finance, in US dollars (see *Stock market* below).
- `CryptoDashboard.Server/` – serves the published client, for local runs and the scenario tests.

Unit tests sit next to each layer (`CryptoDashboard.*.Tests/`), and `CryptoUpdater.Tests/` covers the updater.
`CryptoDashboard.Architecture.Tests/` checks that the layers depend only inward (Domain, then Application, then
Infrastructure and Presentation): it reads the project references and the imports with ArchUnitNET.

`CryptoDashboard.Scenarios.Tests/` holds the browser scenario tests. They are written in Gherkin with
[Reqnroll](https://reqnroll.net/): the `Features/*.feature` files describe what the site does, and the steps in `Steps/`
drive Chrome through [TNagy.Webwright](https://github.com/nagytam/TNagy.Webwright), a Playwright-style browser library
for .NET. The whole solution is tested with:

```bash
dotnet test CryptoDashboard.slnx
```

The browser scenarios use an installed Google Chrome, Chromium or Microsoft Edge; Webwright does not bundle a browser.
If none is found, set `WEBWRIGHT_CHROME` to the executable's path, or let `ChromeInstaller` download Chrome for Testing.
CI uses the Chrome preinstalled on the Ubuntu runner.


## Updating the prices

The **Update price history** workflow (`.github/workflows/update-prices.yml`) does this automatically. It runs
every hour, at 7 minutes past the hour (UTC), and:

1. runs `CryptoUpdater`, which writes the price and economic files into `CryptoDashboard.Infrastructure/Data/`, then imports
   them into the datafeed database, backs it up and writes the archive `CryptoDashboard.Infrastructure/Data/DataFeeds.zip`;
2. if any file changed, commits them to a new branch `price-update-<run id>` and opens a pull request into `main`;
3. runs the unit tests (Domain, Application, Infrastructure and Presentation) on the new data. A failing test stops the
   run before anything is pushed. The browser scenarios are not run here; CI runs them on every push to `main`;
4. enables auto-merge (squash). GitHub merges the pull request once its required checks pass; if it is already
   mergeable with nothing to wait for, the workflow merges it directly;
5. starts the **Deploy to GitHub Pages** and **Deploy to tnagy.app** workflows, so both sites are rebuilt with the new data. Pushes made with the workflow's own
   token do not start other workflows, which is why the deploy is started explicitly.

A download that fails for a passing reason (a network error, a timeout, HTTP 408, 429 or 5xx) is tried up to three times
(`CryptoUpdater/RetryHandler.cs`). If nothing changed, the run stops after step 1. If the updater fails for any symbol, the run exits with an error
before the commit step, so none of its files are published. The workflow can also be started by hand from the
Actions tab (**Run workflow**). Its `base_branch` input names the branch the pull request targets; use a branch
other than `main` for test runs, which then do not deploy.

Only days that have ended (UTC) are stored, so a price is never published as a close while its day is still open.

To update the files by hand, run this from the repository root:

```bash
dotnet run --project CryptoUpdater
```

Then commit the changed files in `CryptoDashboard.Infrastructure/Data/`; pushing to `main` triggers the deployment.

The run also downloads the US M2 money stock (FRED series `M2SL`, monthly, billions of USD) into
`USDM2.txt.gz`, the total public debt (FRED series `GFDEBTN`) into `USDDebt.txt.gz`, and the US consumer price
index (FRED series `CPIAUCSL`, monthly, index 1982-1984 = 100) into `USDCPI.txt.gz`. The files are embedded like the
price files and are read through `IMoneySupplyHistory`, `INationalDebtHistory` and `IConsumerPriceHistory`. The
Economy page shows them together.

The run also downloads the daily US dollar exchange rates of the Federal Reserve's H.10 release (FRED series `DEXUSEU`,
`DEXUSUK`, `DEXUSAL`, `DEXJPUS`, `DEXCAUS`, `DEXSZUS`, `DEXCHUS`, `DEXINUS`, `DEXKOUS`, `DEXMXUS`) into the `fx/`
folder, one file per series. FRED sets the direction of each series, and `IExchangeRateHistory` returns them with the
direction kept (`EUR` to `USD`, `USD` to `JPY`, ...). `CurrencyConversion.ConvertAmount` converts an amount between two
currencies on a given day, through US dollars.

The run also downloads the US Treasury's constant maturity yields of 1, 5, 10 and 20 years (FRED series `DGS1`, `DGS5`,
`DGS10` and `DGS20`, percent per year) into `USDYield1Y.txt.gz`, `USDYield5Y.txt.gz`, `USDYield10Y.txt.gz` and
`USDYield20Y.txt.gz`. They are the risk-free benchmark and are read through `IRiskFreeRateHistory`.

The run also downloads the 10-year government bond yield of 32 countries (FRED series `IRLTLT01<country>M156N`, the OECD long-term government bond yields, monthly, percent per year) into `riskfree/<CODE>.txt.gz`, one file per country under `CryptoDashboard.Infrastructure/Data/riskfree`. The countries are listed in `RiskFreeCountries` (`CryptoDashboard.Domain/RiskFree`). The Risk-free rate page shows the latest observation of each, read through `IRiskFreeRates`, and warns when it is more than two months old.

The run also keeps the **commodity futures** up to date, from Yahoo Finance: the 10 most common commodities, crude oil (WTI,
`CL=F`), Brent crude (`BZ=F`), natural gas (`NG=F`), gold (`GC=F`), silver (`SI=F`), copper (`HG=F`), platinum (`PL=F`),
palladium (`PA=F`), corn (`ZC=F`) and wheat (`ZW=F`). Each is the front-month contract, so the series rolls at each expiry and
is not a spot price. One file per commodity is written to `commodities/<CODE>.txt.gz` (`OIL`, `BRENT`, `NATGAS`, `GOLD`, ...)
and read through `ICommodityPrices`. The Commodities page shows all of them.

The run also downloads the **Bitcoin network** figures from blockchain.info (hash rate, difficulty, transactions, fees in USD
and unique addresses), one row per day in `network/BitcoinNetwork.txt.gz`, read through `IBitcoinNetwork`. The whole history
is downloaded on every run, and the page for it is the Bitcoin network page.

Some large one-day moves are real: the first listing days of a coin, and the rallies and crashes of 2017, 2018, 2021 and
2024. The validator stops a run on any daily move above 50% so that a bad print is not stored. A move is listed in
`CandleValidator.ConfirmedLargeMoves` only after it has been checked by hand: the new level holds in the days after it, or
another venue shows the same close. Add a day there only after that check.

The run also keeps the **stock market** up to date, from Yahoo Finance. The candidate companies are listed in
`CryptoUpdater/Stocks/StockUniverse.cs`: the US companies, the Swiss Market Index companies (tickers end in `.SW`) and the BUX companies (tickers end in `.BD`).
Every run quotes them and ranks them by market capitalization in US dollars. The 20 largest are kept,
with their valuation and financial figures, in `stocks/StockFundamentals.txt.gz`, and each has its daily candles in
`stocks/<SYMBOL>.txt.gz` (for example `stocks/AAPL.txt.gz` or `stocks/NESN.SW.txt.gz`). A Swiss company is quoted in francs and a Hungarian one in forints, so their
prices and figures are converted to US dollars at the FRED rates in `fx/` (`DEXSZUS`, `DEXUSEU` and `DEXHUUS`), day by day for the candles,
so every stock file is in US dollars. The candles are updated on every run. The company list is only
taken again once a new trading session has closed, so it changes at most once a day. A candidate that Yahoo cannot quote is
logged and left out of the ranking; fewer than 20 quoted companies is a failure. The stock market page reads these files
through `IStockMarket`, and the Settings page shows Yahoo Finance as its source. A stock market is closed on weekends and
holidays, so its candles have gaps, and the gap check that the coin files use does not apply to them.

The run also keeps the **largest holders** up to date: the account with the largest balance of each coin, read on every run into
`holders/LargestHolders.txt.gz` (one row per coin: symbol, source, address, balance, label, whether it is a contract, and the UTC day).
XRP comes from XRPScan's balance list and ETH from the Blockscout explorer's address list sorted by balance; both need no API key.
Coins without such a free source (for example BTC, SOL, ADA and DOGE) are not listed. A source that fails keeps the row stored
before, and the Largest holders page reads the file through `ILargestHolders`. The Settings page shows both sources.

The run also keeps the **mortgage rates** of the Swiss providers up to date, from VermögensZentrum's mortgage comparison.
Each row of `mortgages/MortgageOfferings.txt.gz` is one provider, with its fixed rate for each term from 1 to 15 years (an
empty cell when it offers no such term), its variable rate and the day of the rates. The Mortgage rates page reads the file
through `IMortgageOfferings`, and the Settings page shows VermögensZentrum as its source.

The rate decision dates of the Federal Reserve, the Bank of England, the Swiss National Bank and the European Central Bank
are not downloaded. They are kept in `StaticRateDecisionCalendar` (`CryptoDashboard.Infrastructure/Economy`), from each
bank's published calendar, and must be updated by hand when a bank publishes new dates.

Options: `--output <dir>` (default `CryptoDashboard.Infrastructure/Data`), `--start <yyyy-MM-dd>` (first day
for new files, default `2020-01-01`), `--archive-only` (downloads nothing; only rebuilds `DataFeeds.zip` from the files
in the output directory).

The web app embeds `DataFeeds.zip`, not the files. On first use it restores the database from the archive, and every
datafeed is read from that database. The archive is rewritten only when a file changed.

## Browser notifications

The **Price alerts** page has a button that asks the browser for permission to show alerts as browser notifications
(`CryptoDashboard/wwwroot/js/notifications.js`). The browser allows the request only from a click, and it keeps the answer;
the site cannot change it, and the visitor can turn it off in the browser's site settings. A notification is shown in
addition to the notice on the page, and only while the site is open, since the alerts are checked by the live price
stream of an open tab.

## Asking the assistant

The dashboard has an "Ask about the prices" chat below the table. It is the `BrowserAiPanel` of the NuGet package
[`TNagy.Blazor.BrowserAI`](https://github.com/nagytam/TNagy.Blazor.BrowserAI), which lists the models, loads
them and runs the chat. The default model is **Gemini Nano**, Chrome's built-in model, which runs inside the browser
through the Prompt API. Desktop Chrome downloads it once, from a button in the panel.

The package's catalog offers in-browser models through WebLLM, Transformers.js, LiteRT-LM, wllama and WebNN, and any
OpenAI-compatible endpoint with CORS enabled. The **AI model** page shows the browser model picker, the endpoint
settings and what the chosen model can do. The package loads its runtimes from `esm.run`, so `index.html` allows
that origin in `script-src` and blob workers in `worker-src`.

The price tools are `IAiTool`s, registered in `CryptoDashboard.Application/DependencyInjection.cs`. The chat panel
offers each of them to the model through `AiToolBridge` (`CryptoDashboard.Presentation/Services/AiToolBridge.cs`),
which translates the schema and the arguments, and sets the daily price source chosen in Settings before each call:

- Prices: `list_coins`, `get_latest_price`, `get_price_change`, `get_price_range`, `get_live_price`
  (realtime ticks), `get_price_forecast`.
- Economy: `get_consumer_prices`, `get_money_supply`, `get_national_debt`, `get_treasury_yields`,
  `get_rate_decisions`, `get_exchange_rate`, `get_country_risk_free_rates`.
- Stocks: `list_stocks`, `get_stock`.
- Holders: `get_largest_holders`, `get_institutional_holders`.
- Bitcoin treasury companies: `get_bitcoin_treasury_companies`.
- Crypto policy: `get_crypto_regulation`, `get_bank_crypto_policies`.
- Pillar 3a: `get_pillar3a_rates`.
- Pension funds: `get_pension_fund_rates`.
- Risk: `get_risk_statistics`, `get_return_correlation`.

A tool that lists rows takes an optional filter and a `limit` (default 10, at most 50). The package gives the
tools to the model as text (`<tool_call>` blocks), so every runtime can use them. Keep tool results short.

The package is configured in `CryptoDashboard/Program.cs` (`AddBrowserModels`). Its settings, such as the memory
budget and the models offered, are in the package's `BrowserModelOptions`. The assistant's system prompt, with
today's date and the coins that have a price history, is `CryptoDashboard.Application/Assistant/AssistantPrompt.cs`.

## Price forecast

The **Forecast** page predicts the daily close of a coin for the next 7, 30 or 90 days, using
[ML.NET](https://dotnet.microsoft.com/apps/machinelearning-ai/ml-dotnet).

- The model is a linear regression trained with ML.NET's SDCA trainer. It learns the next day's log return
  (in percent) from the previous 10 log returns of that coin, and the forecast feeds each prediction back in,
  one day at a time. Training uses one thread so that the result is reproducible.
- The 95% band is the recent realized volatility (the last 30 days) scaled by the square root of the horizon.
- It runs in the browser, so only managed ML.NET code is used. The time-series trainers (SSA) need native MKL,
  and FastTree reads process statistics. Neither runs in WebAssembly.
- A coin needs at least 60 daily candles. The adapter is `CryptoDashboard.Infrastructure/Forecasting/MlNetPriceForecaster.cs`
  and is registered through `IPriceForecaster`.

A forecast from past closes is an estimate, not a prediction, and not financial advice.

## Cryptographic algorithms

The **Cryptography** page (`/cryptography`) lists the symmetric, hash, password, asymmetric and post-quantum
algorithms with a status badge (Safe, Deprecated or Broken, with the year), and a quantum rating (quantum-safe,
weakened or vulnerable). Each algorithm has its own page (`/cryptography/{slug}`) with the details, the
standard, the replacement for the unsafe ones and a .NET C# example.

- The catalog is `CryptoDashboard.Domain/Cryptography/CryptoAlgorithmCatalog.cs`. It is compiled into the app and
  is a snapshot: update `AsOf` and the entries when the standards change.
- The C# examples are in `CryptoDashboard.Presentation/Cryptography/CryptoCodeExamples.cs`. An unsafe algorithm
  shows its replacement's example, so the page never teaches the broken call. The Ed25519 and X25519 examples
  need the NSec.Cryptography package, since .NET has no built-in support for them.
- The coins and the algorithms they rely on are in `CryptoDashboard.Domain/Cryptography/CryptoCoinCatalog.cs`. The
  page lists, for each algorithm, the coins that would be affected if it were broken. Each coin links to catalog
  entries only, so a coin that uses a variant without its own entry is listed under the closest one.

## Consensus mechanisms

The **Consensus** page (`/consensus`) describes proof of work (PoW) and proof of stake (PoS): how each one agrees on the
next block, its strengths and trade-offs, and the coins that run it with their concrete variant (for example Scrypt or
Ouroboros). The coins are in `CryptoDashboard.Domain/Cryptography/ConsensusCoinCatalog.cs`; the texts are in the page
itself and translated like the rest of the UI.

## Block explorers

Each coin page (`/coin/...`) links to the block explorer of its chain: mempool.space for BTC, Blockscout for ETH and
XRPScan for XRP. The Bitcoin coin page also links to the live **Block explorer** page (`/block-explorer`). The explorers
are listed in `CryptoDashboard.Domain/Explorers/BlockExplorer.cs`.

## Networks, supply, futures, options, ETFs, chains, sentiment and security

Each page is fed by one file that CryptoUpdater writes into `CryptoDashboard.Infrastructure/Data/` on every run (the market
sources are in `CryptoUpdater/Market/`, run by `MarketDataUpdater`). A failed source keeps its stored file.

- **Bitcoin mempool and Lightning** (`/bitcoin-mempool`): the fee tiers, the transactions waiting in the mempool and the size of
  the Lightning Network, from mempool.space. The file `network/BitcoinMempool.txt.gz` keeps one snapshot a day, so the history
  starts with the first run.
- **Ethereum network** (`/ethereum-network`): the daily transactions from the Blockscout explorer, and the gas prices and the base
  fee of the latest run (`network/Ethereum.txt.gz`). The burned amount is not shown: the free explorer data has no daily series of it.
- **Coin supply** (`/supply`): the circulating, total and maximum supply of each coin from CoinGecko (`supply/CoinSupply.txt.gz`).
  How each protocol creates new coins is in `CryptoDashboard.Domain/Supply/CoinSupply.cs` (`IssuanceRules`), written by hand with
  an `AsOf` date.
- **Futures funding and open interest** (`/derivatives`): the funding rate, the open interest and the long/short ratio of each
  perpetual-futures market on Binance (`derivatives/Derivatives.txt.gz`). The first run pages back through the funding history to
  2020. Binance gives only the last 30 days of open interest and the ratio, so each run keeps the days it has seen.
  The page also shows the top-trader position ratio and the taker buy/sell volume ratio of each market, from Binance
  (`derivatives/LongShortRatios.txt.gz`, the same 30-day rule).
- **Liquidations** (`/liquidations`): the long and short liquidations of BTC, ETH, SOL, XRP and DOGE in US dollars, by day, and a
  heatmap of the price bands they happened in, from the public liquidation feed of OKX (`derivatives/Liquidations.txt.gz`). The feed
  shows only the most recent orders, and the updater reads at most ten pages of 100 per market each hour. The totals are therefore a
  lower bound, not the full market: an hour the updater could not read in full holds only the part it saw. Binance's liquidation
  endpoint needs an API key, and the free sources with full history need a paid plan or a key.
- **Fear and greed index** (`/fear-greed`): the full history from alternative.me (`sentiment/FearGreed.txt.gz`).
- **Stablecoins** (`/stablecoins`): the total value of all stablecoins by day, and the largest ones with their price, from DefiLlama
  (`stablecoins/TotalStablecoins.txt.gz` and `stablecoins/TopStablecoins.txt.gz`).
- **Hacks and exploits** (`/security-incidents`): the whole list of DefiLlama's known hacks, newest first (`security/Hacks.txt.gz`).
  Proof-of-reserves reports of exchanges are not shown: there is no free, machine-readable source of them.
- **Bitcoin energy use** (`/bitcoin-energy`): an estimate, not a measurement. It is the hash rate of the Bitcoin network times the
  efficiency of the mining hardware, which is an assumption (25 J/TH by default, adjustable on the page). It uses the existing
  blockchain.info figures, so it needs no new file.

- **Solana network** (`/solana`): the daily transactions without votes, the transactions per second over the last hour, the epoch,
  the supply and the validators, from a public Solana RPC node (`network/Solana.txt.gz`). The daily count is the difference of the
  cumulative count between two days.
- **Value locked by chain** (`/chain-tvl`): the DeFi value locked on eleven blockchains, the whole daily history from DefiLlama
  (`chains/ChainTvl.txt.gz`). The chains are listed in `CryptoUpdater/Market/ChainTvlUpdater.cs`.
- **Options** (`/options`): the BTC and ETH options of Deribit, one snapshot a day: the open interest of calls and puts in US
  dollars, the 24-hour volume, the price of the underlying and the 30-day at-the-money implied volatility
  (`options/Options.txt.gz`). The volatility uses the expiry nearest 30 days ahead and the strike nearest the price.
- **Hash price and miner profitability** (`/hash-price`): computed in the browser from the Bitcoin network file and the bitcoin
  price history, so it needs no new file. The hash price is the block subsidy and the fees of the network, valued at the bitcoin
  price, divided by the hash rate. The page adds the electricity of a machine at the efficiency and price entered, the pool fee,
  and the bitcoin price at which the electricity alone is paid. The rules are in `CryptoDashboard.Domain/Mining/MinerEconomics.cs`.
- **Spot Bitcoin ETFs** (`/spot-bitcoin-etfs`): the daily closing price and the shares traded of the ten US spot Bitcoin ETFs,
  from StockAnalysis (`etf/SpotBitcoinEtfs.txt.gz`). The page shows trading volume, not net flows: a net flow needs the shares
  outstanding each day, and the free sources do not publish them. Farside and SoSoValue, the usual flow sources, return 403 to
  automated requests. The page has a fund detail section: one fund's dollar volume over time, its share of the day's total, and its
  averages over 5 and 30 days.
- **Correlation matrix** (`/correlation-matrix`): the correlation of the daily changes of the selected coins, the US and world stock
  indices, the commodity futures and the largest companies, over one, three or five years or the whole history. It is computed in the
  browser from the embedded price files, so it needs no new file.
- **Bitcoin rainbow chart** (`/bitcoin-rainbow`): a log-regression trend of the Bitcoin price from the embedded history (from 2014,
  the first day of that file) with eight bands around it, and the band the latest price is in. The bands and their labels are this
  app's own approximation of the public idea, not the published values of another chart. It is computed in the browser.

- **Spot Bitcoin ETF flows** (`/etf-flows`): the net flow of a fund, the money that went into it or out of it. A fund creates shares when money comes in and redeems them when money goes out, so the change in the bitcoin it holds is the net flow, valued at that day's bitcoin close. The bitcoin held and the shares outstanding come from each issuer's holdings report, kept in `etf/SpotBitcoinEtfHoldings.txt.gz` (one row per fund and report day). Only the funds whose issuers publish such a file are included: iShares Bitcoin Trust (IBIT) for now, through `EtfHoldingsUpdater.Issuers`. The issuers' files give only the latest report, so the history starts with the first run, and the first flow appears with the second report. The flows are estimates: the sponsor fee lowers the bitcoin held each day, and the bitcoin is valued at one daily close.

- **Mining pools and difficulty** (`/mining`): each pool's share of the blocks of the last seven days, the Nakamoto coefficient and the share of the three largest pools, and the difficulty adjustment in progress (progress, expected change and retarget date), from mempool.space. The files are `mining/MiningPools.txt.gz` (one row per pool and day, replaced in full each run) and `mining/DifficultyAdjustment.txt.gz`. The Nakamoto coefficient is the fewest pools that together found more than half the blocks.

- **Bitcoin treasury companies** (`/bitcoin-treasuries`): the companies that hold bitcoin on their balance sheets. The holdings,
  the share of the supply and the value of the bitcoin held come from CoinGecko's public treasury list on every run; the stock
  figures (share price, market capitalization, shares outstanding, 52-week range and the change on the day) come from Yahoo Finance
  once a day, at the first run of the UTC day. The file is `treasuries/BitcoinTreasuryCompanies.txt.gz`, one row per company and day,
  and the updater is `CryptoUpdater/Treasuries/BitcoinTreasuryUpdater.cs`. The page shows the mNAV (the market capitalization divided
  by the value of the bitcoin held) and the cost per bitcoin, when the company reports what it paid. Yen, pounds, Canadian dollars and
  Australian dollars are converted through the FRED series in `fx/`; a company in another currency keeps its currency and its dollar
  figures stay empty. A company Yahoo cannot quote gets no stock figures, and that does not fail the run.
- **Stock exchanges** (`/stock-exchanges`): the stock exchanges of the world ranked by the domestic market capitalization of their listed companies, with the regional totals, and the latest levels of the most important indices from the stock indices feed. The exchange figures are a snapshot from the World Federation of Exchanges (end of May 2026) kept in `CryptoDashboard.Presentation/Services/StockExchangeCatalog.cs`, and must be updated by hand when the federation publishes a new month.

Not built: the token unlock schedules (the DefiLlama emissions API needs a paid plan).

## Local development

Prerequisites: the .NET SDK named in `global.json` (version 11.0, rolling forward to the latest feature band).
The Syncfusion license key is read from `Syncfusion:LicenseKey` in `CryptoDashboard/wwwroot/appsettings.json`. The file
in the repository leaves it empty; the CI and deploy workflows write it from a repository secret.

```bash
dotnet run --project CryptoDashboard
```

The tests are described in the Architecture section above.

## Deployment

`.github/workflows/deploy.yml` publishes the app and deploys it to GitHub Pages after the **CI** workflow
passes for a push to `main`. It also runs when started by hand, and when the hourly price update merges new data.
In the repository settings, set **Pages → Source** to **GitHub Actions**. To make the deploy wait for CI in every case,
require the CI check on `main` in the branch protection rules.

`.github/workflows/deploy-azure.yml` publishes the same client to Azure Static Web Apps. It runs after a successful CI run
for a push to `main`, or when started by hand. Its Syncfusion license key is written from the same kind of repository secret
as the GitHub Pages build.

`.github/workflows/deploy-tnagy-app.yml` publishes the client to the tnagy.app server. It runs on the same occasions as the GitHub
Pages deployment. The host and GitHub settings it needs, and the nginx locations for `/CryptoDashboard/`, are in the tnagy.app repository's [host guide](https://github.com/nagytam/tnagy.app/blob/main/docs/HOST.md).

## Analytics

Site traffic is measured in Google Analytics, through Google Tag Manager. The site asks each visitor first:
nothing is loaded until the visitor allows analytics, and the choice can be changed on the Disclaimer page.
The choice is stored in the browser's localStorage under `cryptodashboard.analytics` and is never sent to the server.

- Loader: `CryptoDashboard/wwwroot/js/analytics.js` (loads the tag manager container only when allowed)
- Choice and loading: `CryptoDashboard.Presentation/Services/AnalyticsConsent.cs`
- Notice shown until a choice is made: `CryptoDashboard.Presentation/Components/AnalyticsNotice.razor`

Site traffic report:
[Intelligent Home report](https://analytics.google.com/analytics/web/#/a8537238p566144153/reports/intelligenthome)

## License

CryptoDashboard is released under the MIT License (see `LICENSE`). Third-party components,
including Syncfusion Essential Studio (under its own license agreement), are listed in
`THIRD-PARTY-NOTICES.txt`. Both files are also published with the site under `legal/`, and the
disclaimer page links to them.

The `wwwroot/legal/` copies of `LICENSE` and `THIRD-PARTY-NOTICES.txt` must be kept identical to
the root files.
