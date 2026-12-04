# Design review: CryptoDashboard

Basis: the tracked code at HEAD d8cf2bd on branch main (working tree clean at the start of the review). Paths are
relative to the repository root and the line numbers refer to that commit. This version replaces the review based on
5cb701b. IDs of findings that still hold are kept; the IDs of fixed findings (U-01, U-06) are retired, and the new findings
take the next free numbers in their category.

## Summary

CryptoDashboard is a static Blazor WebAssembly site with a clear layer structure (Domain, Application, Infrastructure,
Presentation, host) and a price pipeline that refuses to publish suspicious candles. Since the previous review the menu has grown
to 25 links (the old header had 14): stock market, stock indices, holders, mortgage rates, pension funds, Säule 3a,
payment costs, risk-free rates, bank policies, cryptography and a currency converter. The grouped site menu, the language
switch without a reload, the menu's Escape handling, the reduced-motion and focus-visible rules, and the freshness notice
were all improved. Careful financial wording is still the norm: the forecast, the simulator, the holders page and the
stock indices all say that they describe the past and are not advice.

The main risks are unchanged in kind. The Volume column is labelled USDT for sources that report base-coin units (D-01,
high). The Gemini Nano HTTP transport reads an API key from the browser-side configuration (S-01, high, latent). Portfolio
alerts can silently never fire (U-11), and the alert notices say USD while the default feed quotes USDT (U-02). Corrupt
local data is silently replaced on the next save (C-05). Several of the newer data sets are hand-typed snapshots with no
update procedure in the README, and their "compiled on" dates are the same day as the code (D-06). The Disclaimer does not
cover most of the new pages (G-05). A second deployment to Azure Static Web Apps is in the repository but not in the README,
and the hourly price update does not start it (T-09, G-06). Test coverage of the browser scenarios has not kept up: 10 of
the 25 menu links are exercised (T-01).

Positive controls that the review keeps in mind (not findings): the Syncfusion key is not in the repository file, the XML
import disables DTD processing (`CryptoDashboard.Application/Portfolio/HoldingsXml.cs:86-92`), the forecast and the
holders pages state their limits, and all six resource files have the same 949 keys.

Nothing was built, run in a browser, or tested in this review. Findings are based on reading the code and on read-only
searches.

Counts of findings by severity: **high 2** (D-01, S-01), **medium 35**, **low 35**. Total 72.

By category: Usability 13, Accessibility 7, Functionality 8, Architecture and code design 9, Data and price history 7,
Performance 4, Security and privacy 8, Testing and CI 9, Documentation 7.

Change since the previous review (5cb701b): 18 new findings; 3 retired (U-01 and U-06 are fixed, S-09 is a positive control
and no longer counted); P-04 and G-05 raised from low to medium. Previous counts were high 2, medium 27, low 28.

## Method and scope

Read: `README.md`; `.github/workflows/` (ci, deploy, deploy-azure, update-prices, dependabot);
`CryptoDashboard/Program.cs`; `CryptoDashboard/wwwroot/appsettings.json` (key names only, no values); `index.html`;
`staticwebapp.config.json`; `css/app.css` (rules for focus, motion and layout, by grep); `Presentation/Layout/MainLayout.razor`
and `Components/MainMenu.razor`; `Components/AlertWatcher.razor`, `FreshnessNotice.razor`, `LanguageSelector.razor`;
`Services/PersonalData.cs`; the pages that changed or are new (`Pages/*.razor`, by targeted reads and greps across all pages);
the Domain `Prices/RealtimeSources.cs`, `Prices/CandleRules.cs`, `Simulation/StrategyOptimizer.cs`, `Payments/PaymentOptions.cs`;
the Application `Formatting/DataFreshness.cs`, `Prices/LivePriceService.cs`; Infrastructure's manual data sets (pension,
bank policies, institutions, regulation) by their `AsOf` values; the updater's candle sources, `Pillar3a` updater and the
test projects in the solution; the browser scenario feature files (titles and the navigation examples); the test projects
(by counting test attributes and checking for bUnit or axe references).

Read-only commands used: `git log` and `git diff --stat` between 5cb701b and HEAD, `git ls-files`, `find`, `grep`, `wc`,
`du`, `jq` for key paths only.

Not run: no build, no `dotnet test` or `--list-tests`, no Playwright or browser session, no screen reader, no mobile device,
no Lighthouse or axe run, no bundle-size measurement, no check of the GitHub branch protection settings, of the Azure
Static Web Apps resource, or of the Actions run history. Anything that depends on these is marked `needs verification` or
`needs measurement`. Not re-read in this pass: `js/analytics.js`, `Infrastructure/Forecasting/MlNetPriceForecaster.cs`
and `CryptoUpdater/History/CandleValidator.cs`; findings that cite them keep the earlier evidence and say so.

## Findings

### Usability

- **U-02** (medium). Evidence: `CryptoDashboard.Domain/Prices/RealtimeSources.cs:12` (Binance quotes USDT, and it is the
  default realtime source); `CryptoDashboard.Presentation/Components/AlertWatcher.razor:123` and `:132` (the notices say
  "USD"); `CryptoDashboard.Presentation/Pages/Alerts.razor:75`, `:91`, `:127`, `:176`, `:192`, `:226` ("USD level", "Current
  price: {0} USD"). The live page names the quote currency of the feed (`Pages/LivePrices.razor:151`). Issue: the alert
  form and its notices say USD even when the selected feed prices in USDT. Suggestion: take the label from the selected
  source's `Quote`, as the live page does, and use the same quote in the notice.

- **U-03** (medium). Evidence: `CryptoDashboard.Presentation/Pages/Home.razor:50-62` (the "Buy signals" card uses the green
  `is-up` class and "Sell signals" the red `is-down` class; the sub-line says "Latest buy signals, all strategies"). The
  trigger levels in the table have a "Copy" button for each buy and sell trigger (`Home.razor:108-113`, `:131`). Issue: the
  colours make the counts read as a bullish or bearish call, and the copy buttons make the levels read like orders. The
  page does not say that the parameters are fitted to the full history (search for "in-sample" or "full history" in
  `Home.razor` found nothing; the limit is stated on the Simulator page, see F-03). Suggestion: use the neutral card style
  for both counts, put "triggers, not orders" and the fitting limit in the card's sub-line, and name the copy action
  "Copy trigger price".

- **U-04** (medium). Evidence: `CryptoDashboard.Presentation/Pages/Simulator.razor:604-662` (the optimiser writes the
  best fast and slow periods, or the RSI values, straight into `_form`; the optimiser does not keep the earlier values);
  `:52-54` and `:445`, `:468` (an "edited parameters were kept" note exists, but only for the coin change case).
  Issue: the parameters the user typed are replaced at once, with no undo. The earlier partial fix covers the other case
  only. Suggestion: keep the previous values in a "Restore previous" action beside the optimiser results, or show the best
  set as a suggestion that the user applies.

- **U-05** (medium). Evidence: `CryptoDashboard.Presentation/Components/Simulator/SimulatorControlPanel.razor:104-106` (the
  Optimise button is disabled while the search runs, and there is no cancel control), `:114-122` (progress bar);
  `CryptoDashboard.Domain/Simulation/StrategyOptimizer.cs:63-75` (no `CancellationToken` on `OptimizeSmaAsync` and
  `OptimizeRsiAsync`). Issue: a search over the full grid cannot be stopped; the user waits or reloads the page.
  Suggestion: add a Cancel button that passes a `CancellationToken` into the optimiser loop, which already yields every
  100 evaluations (`StrategyOptimizer.cs:27`, `:95`).

- **U-10** (medium). Evidence: `CryptoDashboard.Presentation/Pages/CurrencyConverter.razor:46-50` (amount field, with the
  error text "Enter an amount of zero or more."), `:373-385` and `:376` (the amount is parsed with
  `CultureInfo.InvariantCulture`). Issue: a user with a German or Hungarian number format who types "1.000,50" gets an
  error, and the message does not say which format is expected. The other number fields (`PaymentCosts.razor:192`,
  `MortgageRates.razor:188`) use the same invariant parse. Suggestion: state the expected format in the help text
  ("Use a point for decimals, for example 1000.50") and accept the UI culture's separator as well.

- **U-11** (medium). Evidence: `CryptoDashboard.Presentation/Components/AlertWatcher.razor:90-94` (a portfolio alert is
  checked only when every holding has a live tick); `:70` (the watcher subscribes to the selected realtime source only);
  `CryptoDashboard.Presentation/Pages/Alerts.razor:158` (the text says the value uses the live prices), `:381` (an error is
  shown only when the alert is set). Issue: if one holding's coin is not streamed by the selected source, the portfolio
  alert never fires and nothing on the page says so. Needs verification of which coins each feed streams.
  Suggestion: show a line on the portfolio alert card that lists the holdings without a live price, and offer the feed
  that streams them.

- **U-07** (low). Evidence: `CryptoDashboard.Presentation/Components/AlertWatcher.razor:15-37` (every notice is rendered
  as an inline alert and as a toast, with no cap on their number). Issue: many alerts firing at once fill the page with
  duplicate messages. Suggestion: show one toast per notice, keep the inline list to the latest few, and add "Clear all".

- **U-08** (low). Evidence: `CryptoDashboard.Presentation/Pages/Alerts.razor:40` and `Pages/Portfolio.razor:46` ("This
  browser did not keep the change. It stays until the page is reloaded."). Issue: accurate but reads as a warning about a
  change that was made. Suggestion: "The change is shown now, but this browser could not save it. It will be lost on
  reload." Polish only.

- **U-09** (low). Evidence: `CryptoDashboard.Presentation/Components/AlertWatcher.razor:125` and `:133` use
  `PriceFormatting.Price` (invariant culture), while the rest of the UI uses `DisplayFormat` in the UI culture
  (`CryptoDashboard.Presentation/Localization/DisplayFormat.cs:14-27`). Issue: in German the notice shows "64,123.45" and the
  page shows "64.123,45". Suggestion: format the notice with the UI culture, as the page does. See C-01.

- **U-12** (low). Evidence: `CryptoDashboard.Presentation/Components/MainMenu.razor:13-16` (the panel is rendered when
  open), `:93` (`Toggle` only flips the flag). Issue: opening the menu does not move focus into the panel, so a keyboard
  user has to tab from the toggle to find the first link. Escape and the backdrop are handled (`:107-115`). Needs
  verification with a keyboard and a screen reader. Suggestion: focus the first link in the panel when it opens, and
  return focus to the toggle when it closes.

- **U-13** (low). Evidence: the currency sign is typed into the markup, not formatted from the currency:
  `CryptoDashboard.Presentation/Pages/Home.razor:94-99`, `Pages/StockMarket.razor:38`, `:46`,
  `Pages/MarketCap.razor:32`, `Components/Simulator/SimulatorTradesTable.razor:40-44`, `Components/Economy/EconomyLatestCards.razor:13`,
  `Pages/PaymentCosts.razor:270` (a "CHF " string), `Pages/Economy.razor:269` (a "$" prefix). About twenty places. Issue:
  the sign is a fixed literal, so a figure that is not in USD (the payment costs are in CHF) would be labelled wrongly if it
  were reused on a page that uses the same pattern. Suggestion: add one currency formatter that takes the code, and use it
  for every money figure.

- **U-14** (low). Evidence: `CryptoDashboard.Presentation/Pages/StockIndices.razor:19` (ISO date, `yyyy-MM-dd`, invariant
  culture), against `Pages/MortgageRates.razor:21`, `Pages/PensionFunds.razor:20` and `Pages/PaymentCosts.razor:14` (the
  "d MMMM yyyy" format in the current culture). Issue: the "as of" dates use two formats on different pages. Suggestion:
  use one date helper for the "as of" lines.

- **U-15** (low). Evidence: `CryptoDashboard.Presentation/Pages/AiModel.razor` (its one table has no `table-responsive`
  wrapper; the other 29 table tags in the presentation layer have one). Issue: on a narrow screen the table may overflow the
  page (needs verification in a browser). Suggestion: wrap it like the others.

### Accessibility

- **A-01** (medium). Evidence: the charts in `Components/Simulator/SimulatorChartCard.razor`,
  `Components/LivePrices/LiveChartCard.razor`, `Components/Economy/EconomyChartCard.razor`, and the new rate chart in
  `Pages/CurrencyConverter.razor:130-176`; `Pages/ForecastPage.razor` has a data table, which is the pattern to copy.
  Issue: the charts are readable by sight only; the new charts have no text alternative either (needs verification of each
  chart's own labels). Suggestion: add a visually hidden summary (start, end, high, low) per chart, and a "Show data as a
  table" toggle where the data is a series.

- **A-02** (medium). Evidence: `Components/AlertWatcher.razor:17` (wrapper with `role="status"` and `aria-live="polite"`),
  `:20` (inline notice with `role="alert"`), `:29` (toast with `role="alert"` and `aria-live="assertive"`). Issue: each
  alert may be read out twice by a screen reader (needs verification). Suggestion: keep one live region (the toast, or the
  wrapper) and remove `role="alert"` from the duplicate.

- **A-03** (medium). Evidence: `Pages/Alerts.razor:241-242` (the portfolio alert "Delete" button has no visually hidden
  name), against `:142-143` (the price alert button has the ticker in a visually hidden span). Issue: a list of identical
  "Delete" buttons does not tell a screen reader user which alert each one removes. Suggestion: add a visually hidden
  description to the portfolio alert button (the direction and the level), as the price alert button does.

- **A-04** (low). Evidence: 18 tables in 16 files have no `<caption>`, for example `Pages/StockIndices.razor`,
  `Pages/RiskFreeRates.razor`, `Pages/MortgageRates.razor`, `Pages/PaymentCosts.razor`, `Pages/PensionFunds.razor` (2),
  `Pages/CryptoAlgorithms.razor` (2), `Pages/BankCryptoPolicies.razor`, `Pages/LargestHolders.razor`,
  `Pages/InstitutionalHolders.razor`, `Pages/Regulation.razor`, `Pages/Pillar3a.razor`, `Pages/CurrencyConverter.razor`,
  `Pages/CoinDetail.razor`, `Pages/ForecastPage.razor`, `Pages/AiModel.razor`, `Components/Economy/EconomyCorrelationCard.razor`.
  Issue: a table without a caption is announced without a name. Suggestion: add a `<caption class="visually-hidden">` to each,
  or give the table an `aria-label`.

- **A-05** (low). Evidence: `Pages/Settings.razor:89`, `:351`, `:394` (three "Reset to defaults" buttons with the same text).
  Issue: identical names are not distinguishable out of context. Suggestion: add a visually hidden suffix ("coins",
  "sources", "theme").

- **A-06** (low). Evidence: the world maps are `aria-hidden="true"` SVGs: `Pages/Regulation.razor:50` (countries clickable),
  `Pages/StockIndices.razor:51` (countries with a hover tip, and the text at `:15` says "Hover over a country"),
  `Pages/RiskFreeRates.razor:40`. The tables with the same data are `Pages/Regulation.razor:72` and the indices table in
  `Pages/StockIndices.razor:66-73`. Issue: the maps cannot be used with a keyboard or a touch-only device, and the hover
  tip has no keyboard equivalent. The tables cover the same information. Suggestion: say on each page that the table is the
  keyboard route, and make the hover text also available as a focusable list.

- **A-07** (low). Evidence: `Pages/LivePrices.razor:30` (the status line has `role="status"`); no price announcement exists
  in the tiles or the tick table (no `aria-live` in `Components/LivePrices/*.razor`). Issue: updates are silent for a
  screen reader, which may be right for a stream that changes many times a second. Suggestion: announce a coin's price on a
  user action, not on every tick. Needs verification of the intended behaviour.

### Functionality (missing or possible features)

- **F-01** (medium). Evidence: `Components/AlertWatcher.razor:1-2` (checks alerts while the site is open),
  `Pages/Alerts.razor:24` ("They do not run when the site is closed."). `CryptoDashboard/wwwroot/index.html:16` links a
  manifest; no service worker and no notification code exists (search of `wwwroot` and the .NET code found none). Issue: a
  price alert only works while a tab is open. Suggestion: first, ask for notification permission and show a browser
  notification when an alert fires while the page is in the background. A service worker cannot run alerts with the browser
  closed, which needs a server.

- **F-02** (low). Evidence: `Pages/Portfolio.razor` has XML export and import of holdings; `Pages/Alerts.razor` has no
  export. Issue: alerts cannot be backed up or moved to another browser. Suggestion: add the same XML export and import for
  alerts, reusing the pattern in `CryptoDashboard.Application/Portfolio/HoldingsXml.cs`.

- **F-03** (medium). Evidence: `CryptoDashboard.Domain/Simulation/StrategyOptimizer.cs:12-18` (the grid is ranked on the same
  history it is judged on; the doc comment says the result is in-sample). Issue: the simulator shows the best of several
  thousand fitted results, which looks like evidence. The page states the limit, but the result table has no out-of-sample
  check. Suggestion: add an option to fit on the first part of the period and report the rest (walk-forward), with the two
  numbers side by side.

- **F-04** (low). Evidence: `CryptoDashboard.Infrastructure/Assistant/BrowserGeminiNano/GeminiNanoPrompt.cs` (the prompt does
  not state a reply language, and the UI language is not passed in; the search for "language" in that folder found nothing).
  Issue: the assistant may answer in English in a German or Hungarian UI. Needs verification of the model's behaviour.
  Suggestion: add the UI language to the prompt, for example "Reply in {language}".

- **F-05** (low). Evidence: `Pages/Alerts.razor:52-56` (the alert coin list comes from the price history), and the coin
  checkboxes in `Pages/Settings.razor`. Issue: a user cannot add a coin without a rebuild and an updater change. Suggestion:
  document this on the Settings page, and treat adding a coin as a documented maintainer task (see G-07).

- **F-06** (low). Evidence: export and download actions exist only on `Pages/Portfolio.razor`, `Pages/PriceHistoryPage.razor`,
  `Pages/Simulator.razor` and `Pages/AiModel.razor` (search for "Export" and "Download"). None of the newer data pages
  (stock market, stock indices, largest and institutional holders, risk-free rates, mortgage rates, pension funds, Säule 3a)
  has a CSV export. Issue: the figures cannot be taken out of the site for a spreadsheet. Suggestion: add a CSV download
  for each table, reusing the export helper of the price history page.

- **F-07** (low). Evidence: `Pages/Alerts.razor:52-56` (coins only). Issue: alerts cannot be set on a stock or an index,
  although the stock market and index pages stream daily figures and the alert design (`PriceAlerts.Check`) is generic.
  Needs verification of whether stock prices have a realtime feed (`RealtimeSources.cs` lists three crypto exchanges only).
  Suggestion: document the limit on the Alerts page, and do not add stock alerts until a realtime source exists.

- **F-08** (low). Evidence: `Pages/Pillar3a.razor` and `Pages/PensionFunds.razor` show rates only, while
  `Pages/PaymentCosts.razor` has a working calculator with the same kind of inputs. Issue: a user cannot estimate what a
  contribution or a fund fee would cost over a period. This is a possible feature, not a defect. Suggestion: a small
  calculator on each page that uses the figures on the page and states the assumptions.

### Architecture and code design

- **C-01** (medium). Evidence: two formatters with overlapping methods: `CryptoDashboard.Application/Formatting/PriceFormatting.cs:11-19`
  (invariant culture) and `CryptoDashboard.Presentation/Localization/DisplayFormat.cs:14-27` (UI culture). Issue: a caller
  must know which one is right; the notices picked the wrong one (U-09). Suggestion: keep the invariant one for the
  assistant and the inputs, and make the presentation one the only formatter for user-facing text, notices included.

- **C-02** (medium). Evidence: `Components/AlertWatcher.razor:58` (`_ = SubscribeAsync();`) and `:104`
  (`_ = AnnounceAsync(fired, portfolioFired);`); `Pages/LivePrices.razor:265-269` (`_ = InvokeAsync(...)`) and `:273`
  (`_ = RunClockAsync(_clock);`). Issue: fire-and-forget tasks swallow exceptions, so a failed save or subscription is silent.
  Suggestion: await these in an event handler that catches and logs, or route them through one helper that reports failures
  to the page's warning banner.

- **C-03** (low). Evidence: `Components/AlertWatcher.razor:41` and `:50-52`. Issue: `_coins` is built at start-up from every
  coin's history and is never read (search found no other use). Suggestion: remove it.

- **C-04** (medium). Evidence: `Pages/Simulator.razor` is 690 lines (was 645); the optimiser orchestration sits in the page
  (`AutoOptimizeAsync`, `:604-662`) with the run state and the form. Issue: the page mixes state, orchestration and display,
  which makes U-04 and U-05 hard to change safely. Suggestion: move the optimiser call and its result mapping into a view
  model or an Application service.

- **C-05** (medium). Evidence: `CryptoDashboard.Presentation/Services/PersonalData.cs:95-103` (unreadable stored JSON becomes
  an empty list, and the comment says the next change replaces it); `:45-53` (entries that fail validation are dropped on
  load, so the next save removes them too); `:79` (the save writes the in-memory list). Issue: after a corrupt or
  incompatible value is read, the next change overwrites it, and the original data is lost with no message. Suggestion:
  before the first save over unreadable or partly invalid data, copy the raw value to a backup key (for example
  `cryptodashboard.holdings.backup`) and show a warning on the page.

- **C-06** (low). Evidence: two translation mechanisms: `CryptoDashboard.Presentation/Localization/Loc.cs:6-21` (resource
  strings for pages) and `CryptoDashboard.Application/Localization/Messages.cs` (used in five files). Issue: two places hold
  user-facing text, and they can drift apart. The six resource files have the same 949 keys, but whether the translated
  values are real translations is not checked (needs verification). Suggestion: move the Application messages behind a port
  that the presentation layer implements with the same resource file, and add a test that no value equals its English text
  without an entry on a list.

- **C-07** (low). Evidence: `CryptoDashboard.Infrastructure/DependencyInjection.cs:75`
  (`new OpenAiChatClient(new HttpClient(), settings)`; no timeout, no retry, and the chat's cancellation is not passed in
  (needs verification of the chat component)). Issue: a stalled endpoint keeps the chat waiting until the browser's own
  limit. Suggestion: set a timeout on the client and pass the chat's cancellation token through.

- **C-08** (low). Evidence: `Components/MainMenu.razor:50-89` (the 25 links are written out by hand) against the `@page`
  directives in `Pages/*.razor`; the navigation scenario covers 10 of them (`Features/Navigation.feature:4-20`). Issue: a new
  page can be left out of the menu, or a menu link can point to a missing page, and no test catches either. Suggestion: add a
  test that every top-level `@page` is in the menu or on a list of hidden pages, and that every menu link has a route.

- **C-09** (low). Evidence: reference data written in code: `CryptoDashboard.Domain/Payments/PaymentOptions.cs:31` (fees, with
  `AsOf`), `CryptoDashboard.Infrastructure/PensionFunds/PensionFundRateData.cs:16`, `CryptoDashboard.Infrastructure/Banks/BankCryptoPolicyData.cs:17`,
  `CryptoDashboard.Infrastructure/Regulation/CryptoRegulationData.cs:14`, `CryptoDashboard.Domain/Cryptography/CryptoAlgorithmCatalog.cs:12`.
  Other reference data comes from files (`CryptoDashboard.Infrastructure/Data/`) through the updater. Issue: two conventions
  for the same kind of data, and only the file-based one has a refresh path. Suggestion: one written convention (an `AsOf`
  date, a source line and an update checklist) for every hand-kept data set, and a note in the README (see G-07).

### Data and price history

- **D-01** (high). Evidence: the column header "Volume (USDT)" is on `Pages/Home.razor:77`, `:92`, `:100`,
  `Pages/CoinDetail.razor:139`, `:147`, `:153`, and `Pages/PriceHistoryPage.razor:132`. The values come from the updater:
  `CryptoUpdater/Candles/BinanceCandleSource.cs:26` (kline array, volume at index 5), `CryptoUpdater/Candles/CoinbaseCandleSource.cs:34`
  (candle volume), `CryptoUpdater/Candles/YahooCandleSource.cs:77-103`. Issue: the label says USDT, but the values are a
  quantity of the coin (for example BTC), so a reader can take them for a dollar turnover. Needs verification against the
  vendors' documentation (Binance's kline volume is base-asset volume as far as I know; the Yahoo unit is not checked here).
  Suggestion: rename the column to "Volume (coin units)" everywhere the label appears, including the export header in
  `CryptoDashboard.Application/History/PriceHistoryExport.cs`. If a dollar turnover is wanted, store the quote volume, which the
  updater does not keep today.

- **D-02** (medium). Evidence: `CryptoDashboard.Domain/Prices/CandleRules.cs:7` (`MaxDailyMove = 0.5m`) and `:60-62` (a move
  above the limit is rejected); the updater's validator stops the run for that coin (`CryptoUpdater/History/CandleValidator.cs`,
  not re-read). Issue: a genuine move of more than 50% in a day stops the update for every symbol in the run until someone
  reviews the data by hand, and the only signal is a failed Actions run. Suggestion: name the rejected candle in the job
  summary and the pull request body, and allow a reviewed override listed by date, rather than halting.

- **D-05** (low). Evidence: `CryptoDashboard.Infrastructure/Regulation/CryptoRegulationData.cs:14` (`AsOf` is 2026-12-01) and
  `Pages/Regulation.razor:23` (the date is shown). Issue: the date is shown, but nothing marks the snapshot as old. Suggestion:
  show a warning when the snapshot is older than a set number of months, computed from `AsOf`.

- **D-06** (medium). Evidence: the `AsOf` dates of the hand-kept sets are all 2026-12-04, the date of the current code:
  `CryptoDashboard.Infrastructure/PensionFunds/PensionFundRateData.cs:16`, `CryptoDashboard.Infrastructure/Banks/BankCryptoPolicyData.cs:17`,
  `CryptoDashboard.Domain/Payments/PaymentOptions.cs:31`, `CryptoDashboard.Domain/Cryptography/CryptoAlgorithmCatalog.cs:12`.
  The pages print "compiled on" and "Latest" dates from these (`Pages/PensionFunds.razor:20`, `Pages/PaymentCosts.razor:14`).
  Issue: if the value is the day the code was written rather than the publication date of the source, the page overstates
  how fresh the figures are, and no check flags them. Needs verification against each source's own date. Suggestion: store
  the source's publication date and the day it was read as separate fields, and show a warning when the first is older than
  a set period.

- **D-07** (medium). Evidence: `CryptoDashboard.Application/Formatting/DataFreshness.cs:6-13` (a candle more than 3 calendar
  days old is stale, and the comment assumes "normally one day old"); `CryptoDashboard.Presentation/Pages/StockMarket.razor:32`
  (the notice is used on the stock market page). Issue: the rule was written for daily crypto candles. A stock market is
  closed on weekends and holidays (the README says so, `README.md:104-105`), so after a long weekend or a holiday the
  notice can say "may be out of date" while the update is fine. Needs verification with a holiday example in the stock data.
  Suggestion: count trading days for the stock market, using the dates in its own files, or give the stock page its own
  threshold.

- **D-08** (low). Evidence: the `FreshnessNotice` is used on 8 pages (`Pages/Home.razor:25`, `MarketCap.razor:26`,
  `Simulator.razor:29`, `ForecastPage.razor:24`, `StockMarket.razor:32`, `PriceHistoryPage.razor:26`, `CoinDetail.razor:167`,
  and the components). `Pages/StockIndices.razor`, `Pages/RiskFreeRates.razor` and `Pages/CurrencyConverter.razor` show daily
  figures and have no notice. Issue: a stalled update would go unnoticed on those pages. Suggestion: add the notice, or the
  same "as of" warning, to each daily-data page.

- **D-09** (low). Evidence: `CryptoUpdater/Pillar3a/Pillar3aRatesUpdater.cs:13` (the page URL of a third-party comparison) and
  `:17` (`MinimumProviders = 20`, a guard for a layout change). The mortgage updater reads the same comparison site (README
  `README.md:113-116`). Issue: the data depends on the layout of a third-party HTML page, and the terms of use of that site
  are not checked in the repository (needs verification). The guard and the fixture tests (`CryptoUpdater.Tests/Pillar3aRatesUpdaterTests.cs`,
  `CryptoUpdater.Tests/MortgageOfferingsUpdaterTests.cs`) reduce, but do not remove, the risk. Suggestion: record the terms
  check in the README, and add an alert to the workflow when the guard fails.

### Performance

- **P-01** (medium). Evidence: `CryptoDashboard.Domain/Simulation/StrategyOptimizer.cs:27` (`YieldEvery = 100`), `:88-101`
  (each parameter set runs a full trade simulation; the SMA grid is fast periods 2-60 and slow periods 10-250 in steps of 5,
  and the RSI grid is separate). Issue: the search runs on the browser's thread and takes time that grows with the grid
  (needs measurement in the browser). Suggestion: measure the time per coin and period first; if it is slow, precompute the
  moving averages once per period and reuse them across the grid.

- **P-02** (medium). Evidence: `Pages/LivePrices.razor:265-269` (every tick calls `ReadLatest` and `StateHasChanged` for the
  whole page); `Application/Prices/LivePriceService.cs:27` (300-tick history), `:73-77` (`History` copies the whole list on
  each call, and `ReadLatest` calls it on every tick); `Components/AlertWatcher.razor:54` and `:78-105` (every tick checks
  every armed alert). Issue: the page re-renders and copies the history on every tick, which can be many times a second for
  busy symbols (needs measurement). Suggestion: throttle the render to a fixed rate (for example 4 per second) and keep the
  state update on every tick; read the newest tick without copying the list.

- **P-03** (low). Evidence: `Pages/ForecastPage.razor:37` and `:47` (`@bind:after="Recalculate"`), with `Recalculate` at
  `:258`, which trains the ML.NET model over the last 365 days (`Infrastructure/Forecasting/MlNetPriceForecaster.cs:37`,
  from the previous review, not re-read). Issue: each change of coin or horizon retrains the model (needs measurement).
  Suggestion: cache the trained model per coin, or train once per coin and reuse it for each horizon.

- **P-04** (medium). Evidence: the embedded history is now 3.6 MB in 92 files under `CryptoDashboard.Infrastructure/Data/`
  (measured with `du` and `find` on the working tree; the previous review counted 1.6 MB in 31 files), and it is compiled into
  the WebAssembly app. The ML.NET package is referenced by `CryptoDashboard.Infrastructure/CryptoDashboard.Infrastructure.csproj`.
  Issue: all of the data is part of the first download, including the stock, holder, mortgage and FX files, whether or not
  the visitor opens those pages. Needs measurement of the published download size. Suggestion: measure the published size; if
  the data dominates, serve the stock, holder and rate files as separate static JSON or compressed assets that load on the
  first visit to their page.

### Security and privacy

- **S-01** (high, latent). Evidence: `CryptoDashboard/Configuration/GeminiNanoConfiguration.cs:21` (reads `ApiKey` from the
  same configuration that the browser downloads); `README.md:150-156` (the settings file is public, and says to keep real
  keys out of it). The current `appsettings.json` has no `ApiKey` key (checked by key names). Issue: the design reads a
  secret from configuration that every visitor downloads, so an operator who follows the HTTP option with a real key exposes
  it to anyone who opens the site. The README warns, but the code cannot prevent it. Suggestion: the smallest change is to
  refuse to start with `Transport = Http` and a non-empty `ApiKey` in a published build. The correct option is a
  server-side proxy that holds the key, so the browser never sees it.

- **S-02** (medium). Evidence: the Syncfusion key is written into the published `appsettings.json` from a secret in three
  workflows: `.github/workflows/deploy.yml:10-18`, `.github/workflows/deploy-azure.yml:33-41` and `.github/workflows/ci.yml:23-31`;
  `CryptoDashboard/Program.cs:40-46` registers it. Issue: the key is visible to every visitor of each published site. This is
  normal for a client-side Syncfusion licence, but the terms need checking (needs verification of the Syncfusion licence
  terms). Suggestion: confirm the terms; if they require the key to stay private, use a licence that needs no key for the
  charts, or accept the exposure in writing. Do not commit the key itself.

- **S-03** (medium). Evidence: `.github/workflows/update-prices.yml:14-17` (`contents: write`, `pull-requests: write`,
  `actions: write`), `:39-40` (the updater runs in the same job with the token available), `:78-79` (the same job merges the
  pull request). Issue: a compromised dependency in the updater would have write access to the repository and the Actions
  permission. Suggestion: split the job so that the updater runs with read-only permissions and a second job, with the write
  permissions, only commits and merges the files it received as an artefact.

- **S-04** (medium). Evidence: `.github/workflows/update-prices.yml:78-79` (`gh pr merge --auto --squash --delete-branch ||
  gh pr merge --squash --delete-branch`). Issue: if the auto-merge command fails for any reason, the second command merges the
  pull request at once, which skips the required checks if branch protection does not require them (needs verification of
  the protection rules on `main`). Suggestion: run the direct merge only when the pull request status is clean, and fail
  otherwise.

- **S-05** (medium). Evidence: `CryptoDashboard.Presentation/Services/PersonalData.cs:16-18` (holdings, price alerts and
  portfolio alerts in `localStorage`). The holding editor takes free-text "Institute" and "Account" labels
  (`Components/Portfolio/HoldingEditor.razor:32-37`). Searches of `Pages` and `Components` for "delete all", "clear all" or
  `localStorage.clear` found nothing. Issue: the holdings, their dates and amounts, and the free-text labels are stored in
  plain text, and there is no single control to delete them. Suggestion: add "Delete all data stored in this browser" to
  Settings, which removes the three keys, and say on the Disclaimer that labels should not contain full account numbers.

- **S-06** (low). Evidence: `CryptoDashboard.Presentation/Components/AssistantChat.razor:125` (`exception.Message` is shown
  in the chat). Issue: an internal exception message reaches the visitor and may include the endpoint address. Suggestion:
  show a generic message to the visitor and log the detail to the console.

- **S-07** (low). Evidence: `CryptoDashboard/wwwroot/index.html:18` and `:45` (inline scripts), no Content-Security-Policy.
  `CryptoDashboard/wwwroot/staticwebapp.config.json:18-20` sets only `X-Content-Type-Options` in `globalHeaders`. Issue: the
  app runs without a CSP. GitHub Pages does not let the site set response headers, so there a CSP could only be a `<meta>` tag,
  with hashes for the inline scripts. The Azure Static Web Apps configuration can carry a `Content-Security-Policy` header in
  `globalHeaders`, which the Pages site cannot. Suggestion: move the inline scripts into files, then add a CSP in
  `staticwebapp.config.json` (and a meta tag for the Pages site). Low risk for a static site with no server-side input.

- **S-08** (low). Evidence: `CryptoDashboard/wwwroot/js/analytics.js` (loads Google Tag Manager only after the visitor allows
  it; not re-read in this pass). Issue: the consent is a simple switch, and Google Consent Mode is not used (needs
  verification of whether the tag container configures it). Suggestion: set the consent defaults to denied in the container.
  The current behaviour is right for the stated design; this is a refinement.

### Testing and CI

- **T-01** (medium). Evidence: `CryptoDashboard.Scenarios.Tests/Features/Navigation.feature:4-38` (the menu outline covers 10
  of the 25 menu links; the direct-address outline covers 11 routes); 25 scenario blocks in 12 feature files. Issue: no
  scenario covers the percentage or portfolio alerts, the live prices, stock indices, largest and institutional holders,
  mortgage rates, pension funds, Säule 3a, payment costs, risk-free rates, bank policies, the cryptography pages, the theme,
  or the export of the price history. Suggestion: add one scenario per page for its core action, starting with the
  percentage alert and the portfolio alert, which are the newest and least covered.

- **T-02** (medium). Evidence: no accessibility checker is referenced in `CryptoDashboard.Scenarios.Tests` (search for "axe"
  and "accessibility" found none). Issue: the accessibility findings above would not be caught by the tests. Suggestion: run
  an automated checker (for example axe-core) through Playwright on each page, with the known exceptions listed.

- **T-03** (medium). Evidence: `CryptoUpdater.Tests/` now has five test files with 25 tests, and the project is in
  `CryptoDashboard.slnx:18`, so CI runs them. The hourly job runs four test projects only (`.github/workflows/update-prices.yml:58-61`).
  No test file covers `CryptoUpdater/History/CandleValidator.cs` or `CandleGapChecker.cs`, the rules that stop a bad candle
  from being published. Issue: the job that writes the data does not run the updater tests, and the validator has no test.
  Suggestion: add the validator and gap rules to the tests, and add `CryptoUpdater.Tests` to the loop in `update-prices.yml`.

- **T-04** (medium). Evidence: `.github/workflows/update-prices.yml:55-61` (the price pull request is tested with unit tests
  only; the browser scenarios are left out on purpose), `:83-85` (the deploy is started by hand after the merge),
  `.github/workflows/deploy.yml:23` (manual runs deploy without a CI run on the merged commit). Issue: the price data that
  reaches the live site has not been through the browser scenarios or the CI workflow. Suggestion: run the scenario project
  on the price branch before the merge, or have the deploy job wait for a CI run on the new commit.

- **T-05** (medium). Evidence: `CryptoDashboard.Presentation.Tests` has 42 test methods, and its project file does not
  reference bUnit (search found none). Issue: the components with logic (the alert forms, the holding editor, the simulator
  validation, the converter's amount rule) are tested only through the browser. Suggestion: add bUnit tests for the forms and
  for the alert and portfolio state changes.

- **T-06** (low). Evidence: `.github/workflows/ci.yml:53` (the embedded-data check uses six hard-coded symbols and greps the
  wasm for the file names only). Issue: a new coin, or a file that is present but empty, passes the check. Suggestion: read the
  list from the `Data` folder, and check that each file is non-empty and parses.

- **T-07** (low). Evidence: `.github/workflows/update-prices.yml:27` and `:32` (`checkout@v5`, `setup-dotnet@v5`),
  `.github/workflows/ci.yml:16` and `:19` (`checkout@v7`, `setup-dotnet@v6`), `.github/workflows/deploy-azure.yml:24` and `:29`
  (`checkout@v7`, `setup-dotnet@v6`). Issue: the workflows use different action versions, and the actions are pinned by major
  version only. Suggestion: align the versions, and pin by commit SHA; Dependabot already watches the GitHub Actions ecosystem.

- **T-08** (low). Evidence: `.github/workflows/ci.yml:37` (`-warnaserror`) is good; no `.editorconfig` and no analyzer
  package appear in the tracked files (search found none). Issue: style and coverage are not checked. Suggestion: add
  `dotnet format --verify-no-changes` and a coverage report as an informational step.

- **T-09** (medium). Evidence: `.github/workflows/deploy-azure.yml:4-9` (the Azure Static Web Apps deploy runs after a
  successful CI run on a push to `main`, or by hand); `.github/workflows/update-prices.yml:83-85` (after a price merge the job
  starts only `deploy.yml`, the GitHub Pages deploy). The README says that pushes and merges made with the workflow token do not
  start other workflows (`README.md:64-65`). Issue: after an hourly price update, the Azure copy of the site is not redeployed
  and stays on the older data until the next human push to `main`. Needs verification that the Azure site is live and in use.
  Suggestion: either start the Azure deploy from the price update as well, or remove the Azure workflow if the site is not used,
  and document the decision (see G-06).

### Documentation

- **G-01** (medium). Evidence: `README.md` has an "Analytics" section (`:203-214`) and mentions `localStorage` only for the
  analytics choice (`:207`); no section covers the data kept in the browser (holdings, alerts and settings). The Portfolio and
  Alerts pages explain it (`Pages/Portfolio.razor:30`, `Pages/Alerts.razor:21`). Issue: the README does not state what is stored
  locally or how to remove it. Suggestion: add a "Data kept in this browser" section that lists the `localStorage` keys and the
  reset path (see S-05).

- **G-02** (low). Evidence: `README.md:190-194` ("Local development" is one command). The Chromium install is described in
  the tests section (`README.md:42-50`), and the README does not state the .NET SDK version, although the repository has a
  `global.json` that CI reads (`.github/workflows/ci.yml:21`). Issue: the prerequisites are spread out and the SDK is not
  named. Suggestion: add a short "Prerequisites" list at the top of "Local development" with the SDK version, the Chromium
  install and the Syncfusion key (which is optional for local runs, `CryptoDashboard/Program.cs:40-41`).

- **G-03** (low). Evidence: `README.md:128-129` ("Chrome downloads the model once, from a button on the panel"). The download
  control is on the AI model page (`Pages/AiModel.razor`), and `Components/AssistantChat.razor` has no download control (search
  found none). Issue: the instruction points to the wrong place. Suggestion: correct the sentence.

- **G-04** (low). Evidence: the README does not mention price alerts at all (search for "alert" in `README.md` found nothing),
  while `Pages/Alerts.razor:24` states that alerts run only while the site is open. Issue: a maintainer reading the README
  would not know that alerts exist or how they work. Suggestion: add a short section on alerts and their limit.

- **G-05** (medium). Evidence: `Pages/Disclaimer.razor:17-62` (sections for data, economy, stock market, circulating supply,
  regulation, the forecast, the assistant and analytics). The Disclaimer does not mention the mortgage rates, the pension fund
  rates, the Säule 3a rates, the payment costs, the largest and institutional holders, the bank crypto policies, the currency
  converter, or the cryptography pages (search found none), and it does not mention the optimiser's in-sample limit (see F-03,
  explained on `Pages/Simulator.razor` and `Pages/Home.razor`). Issue: the Disclaimer is where a reader looks for the limits of
  each tool, and the newest tools are not there. Suggestion: add one short paragraph for each new data set in the style of the
  existing ones, and one for the optimiser and the trigger viewer.

- **G-06** (medium). Evidence: `README.md:196-201` ("Deployment" describes GitHub Pages only); `.github/workflows/deploy-azure.yml:1-54`
  (a second deployment to Azure Static Web Apps, with its own Syncfusion key step); `CryptoDashboard/wwwroot/staticwebapp.config.json`.
  Issue: a reader would not know that two hosts are published or which one is the public address. Suggestion: document both
  deployments and the public address of each, or remove the one that is not used (see T-09).

- **G-07** (medium). Evidence: the "Updating the prices" section (`README.md:53-123`) covers the candles, FRED, FX, yields, stocks,
  holders and mortgages, but not the stock index feed (`CryptoUpdater/Indices/StockIndexUpdater.cs`, not mentioned), the
  Säule 3a rates (`CryptoUpdater/Pillar3a/Pillar3aRatesUpdater.cs`), or the institutional holders and the hand-kept sets
  (pension funds, bank policies, payment costs, regulation, cryptography). The README mentions the pension and institutional
  feeds only in the list of assistant tools (`README.md:139-143`). Issue: a maintainer has no written procedure for the
  hand-kept sets, and no list of what each feed needs. Suggestion: add one paragraph per feed, and a checklist for the
  hand-kept sets (see C-09 and D-06).

## Prioritised next steps

1. **D-01** Rename the Volume column to coin units, or store the quote volume (high; misleading label on every price table).
2. **S-01** Stop the HTTP transport from shipping an API key to the browser, or route it through a proxy (high, latent).
3. **U-11** Show which holdings lack a live price on the portfolio alert card, and offer a feed that streams them (medium; alerts can silently never fire).
4. **U-02** Name the quote currency of the selected feed in alerts and notices (medium; wrong unit in alert messages).
5. **C-05** Back up unreadable or partly invalid local data before the next save, and warn the user (medium; silent data loss).
6. **T-09** and **G-06** Decide whether the Azure deploy is live; if so, have the price update start it and document both hosts (medium; the Azure copy can stay on old prices).
7. **D-07** and **D-06** Use trading days for the stock freshness notice, and check the source dates of the hand-kept data sets (medium; misleading freshness dates).
8. **T-03** Add validator tests for the updater and run the updater tests in the hourly job (medium; the job that writes the data has no validator tests).
9. **A-02** and **A-03** Remove the duplicate live announcements and name the portfolio alert delete buttons (medium; screen reader users).
10. **S-04** Remove the fallback direct merge, or make it run only when the checks have passed (medium; it can skip the required checks).
