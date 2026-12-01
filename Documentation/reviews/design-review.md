# Design review: CryptoDashboard

Basis: the tracked code at HEAD 343d1e1 on branch main, plus the untracked files listed in `git status` at the start of
this review (SimulationRun, ForecastBacktest, CoinCatalogue, DataFreshness in two places, ChartRange, ChartDataTable,
ChartDataSeries, FreshnessNotice, SimulationTradesExport, UpdaterRules and their tests, and CryptoUpdater.Tests).
Paths are relative to the repository root. Previous version: this file at HEAD before this update (it stays in git history).

Status values: **open**, **partly fixed** (counted as open, with the residual named), and **new**. Fixed items are listed under
Method and scope, not repeated as findings.

## Summary

CryptoDashboard is a static Blazor WebAssembly site with a clean layer structure, a candle-checking price pipeline, careful
financial wording (the triggers are "not suggested orders", the simulator and forecast are not advice) and a clear
disclaimer. Recent work fixed four earlier findings: the live prices now name their quote currency (U-03), the stored
optimal parameters are applied only to the Yahoo history (D-03), the deploy workflows wait for CI on a push to main
(T-01), and the hourly price update runs the unit tests before it merges (T-02). Four more are partly fixed (D-04, D-05,
A-08, T-06).

The main new risk is in the uncommitted work. The working tree most likely does not compile: two `DataFreshness` classes
in different namespaces are imported together by two pages and a component, and the forecast backtest test calls a method that does not
exist (T-13, needs verification by building). Several new pieces are not wired into any page or into the updater, and the
updater tests exercise a copy of the rules that the hourly job does not run (C-19, T-15). The user-facing problems that
remain are the Volume column labelled USDT for sources in different units (D-01), the price-update commits that reach the
live site without the build gate (T-16), the stale-data warning on two pages only (D-14), missing attribution for the
regulation data and map (S-15), the Syncfusion key in the published settings file (S-02), and the low contrast of warning
text (A-03). Nothing was built or run.

Counts (findings with status open or partly fixed, and new):

- Previous findings (105): fixed 4, partly fixed 4, still open 97.
- Previous findings by severity after this review (101 open or partly fixed): high 1, medium 43, low 57. D-05 is re-rated
  from high to medium because its misleading claim is fixed; the residual is the missing as-of dates.
- New findings (20): high 1, medium 10, low 9.
- Total open items: 121 (high 2, medium 53, low 66).

## Method and scope

- Read in full or in the relevant parts: README.md; CryptoDashboard/Program.cs; wwwroot/index.html, appsettings.json,
  js/gemini-nano.js, js/analytics.js (structure only; no identifiers copied); css/app.css (focus, motion, navigation,
  grids, warning colours); every page under Presentation/Pages (Home, Simulator, PriceHistoryPage, LivePrices, CoinDetail,
  MarketCap, Economy, ForecastPage, AiModel, GeminiNano, Regulation, Settings, Disclaimer, NotFound); Layout/MainLayout.razor;
  Components (AssistantChat, AnalyticsNotice, LanguageSelector, DataSourceCredit, ChartDataTable, FreshnessNotice); the
  Domain simulation, strategy, signal, optimiser, forecast-backtest and catalogue code; the Application assistant, price,
  freshness, export and settings code; the Infrastructure price feeds, forecaster, assistant clients and regulation data;
  CryptoUpdater/Program.cs and UpdaterRules.cs; the four workflows (ci, deploy, deploy-azure, update-prices); the
  Scenarios feature files and step support; the new and existing unit test files (names and the calls they make).
- Data was read only through gzip with tail, to confirm the last candle date of three committed BTC files (all 2026-11-30).
- Counts: test methods by attribute, not by running them. Domain 71, Application 116, Infrastructure 87, Presentation 30,
  CryptoUpdater 12 (316 in total; the three ForecastBacktest tests do not compile, see T-13). Browser scenarios: 9 features
  and 17 scenarios (Reqnroll, not counted by attribute).
- Not run: no build, no test run, no browser session, no screenshots, no Chrome or Gemini Nano check, no GitHub Actions run
  or history, no branch-protection check, no network calls. Git was used only for log, show, status and grep. Findings that
  depend on a rendered page, a build result, runtime timing, Syncfusion behaviour, licence terms or repository settings are
  marked needs verification.
- Calculated, not measured: the warning-text contrast (from the stored colours) and the simulator grid sizes (from the code).
- Line references for files not changed in the recent commits were spot-checked against the current code; where a line had
  moved, the new number is given.
- Commit labels: 817a023 and b265501 name IDs that do not match this document (817a023 names D-02, D-03 and U-04; b265501
  names U-01 and S-01). In this document, D-02 (source start dates), U-04 (24h and 7d headers) and U-01 (simulator
  overwrite) are still open, and S-01 (bearer-token field) is still latent. Each commit's content was checked by its effect.

### Resolved since the previous version

- **U-03** fixed (343d1e1). Realtime sources name their quote currency (Domain/Prices/RealtimeSources.cs:5-7: "USDT" for
  Binance, "USD" for the others). The live page labels prices and volumes with the quote of the selected feeds
  (Pages/LivePrices.razor:329-330).
- **D-03** fixed (343d1e1). The stored parameters apply only to the Yahoo history (Domain/Simulation/OptimalDefaults.cs:42-43,
  `AppliesTo`). The simulator says so (Pages/Simulator.razor:108 names the Yahoo history; the other-source message is in the
  same block). The home page shows "Not fitted to this source" for each trigger and signal (Pages/Home.razor, trigger cells).
- **T-01** fixed (343d1e1). deploy.yml and deploy-azure.yml run on a successful CI workflow_run for a push to main, or by hand.
  The price-update path still dispatches the deploy without a CI gate (see T-16).
- **T-02** fixed (343d1e1). update-prices.yml:58-60 runs the Domain, Application, Infrastructure and Presentation unit tests on
  the new data before the pull request is opened (the second suggested option). The residual is T-16.
- Partly fixed, still open (full entries in the findings): D-04 (refit in 817a023, no test or script yet), D-05 (the disclaimer claim is corrected, no as-of dates yet), A-08 (some tables have captions and scopes), T-06 (updater tests added, but not in the solution and not wired).
- Other changes: the home page triggers show only the level that changes the position, with "Already holding" or "Not holding"
  for the other side (b265501; Domain/Simulation/TradingSignals.cs, Domain tests). Analytics now asks before loading
  (b265501; Components/AnalyticsNotice.razor, Services/AnalyticsConsent.cs). The Gemini Nano page no longer fails when
  `LanguageModel.params` is missing (971d948; wwwroot/js/gemini-nano.js:124-133). The regulation page and its translations
  were added (1c7bdad, 817a023).

## Findings

### Usability

- **U-01** (medium, open). Evidence: Pages/Simulator.razor:40 (`@bind:after="ApplyOptimalDefaults"`) and the method
  `ApplyOptimalDefaults` at the end of the code block (about :817-827). Issue: changing the coin overwrites the SMA and RSI
  fields the user has edited, with no notice. Suggestion: apply the coin's defaults only while the fields still hold the
  previous coin's defaults; otherwise keep the edits and say so, with the existing "Restore optimal values" button (about :104-112).

- **U-02** (medium, open). Evidence: Pages/CoinDetail.razor:89 says "Use the toolbar to reset", but the toolbar (:79-88) has no
  reset control. Pages/MarketCap.razor:88 says "Use the range buttons to reset" and the chart key is the range label (:100).
  Pages/Economy.razor:121 has the same hint and the chart key at :125. Compare Pages/LivePrices.razor:165-167, which has a real
  "Reset zoom" button. Issue: clicking the active range does not rebuild the chart, so the zoom stays. Suggestion: add a
  "Reset zoom" button that changes the chart key, as the live page does, and correct the hint text (needs verification in a browser).

- **U-03** fixed (see Resolved).

- **U-04** (low, open). Evidence: Pages/Home.razor:74-75 and :95-96 ("24h", "7d"); Pages/MarketCap.razor:139 and :164;
  Application/Prices/MarketCapitalization.cs:51 (`ChangePercent(1)`); Domain/Prices/CoinPrice.cs:15. Issue: the headers say
  hours and days, but the values are one and seven daily candles. Suggestion: rename the headers "1 day" and "7 days", or add a
  tooltip that says the values are daily candles.

- **U-05** (medium, open). Evidence: Pages/Home.razor:76-79 (30d, day high, day low and volume are hidden below lg or xl);
  Pages/CoinDetail.razor:138 and :151 (volume hidden below md); Pages/ForecastPage.razor:150-151 (low and high hidden below md);
  Pages/MarketCap.razor:136 and :153 (supply hidden below md). Issue: on a tablet or phone these figures are reachable only by
  widening the window. Suggestion: add a per-row details control that shows the hidden values, or order the columns by priority.

- **U-06** (medium, open). Evidence: Layout/MainLayout.razor:13-25 (eleven links in the navigation); wwwroot/css/app.css:216-217
  and :1102-1104 (`overflow-x: auto` with a hidden scrollbar). Issue: on narrow screens the later links scroll sideways and are
  easy to miss. Suggestion: group the links, or use a menu button below a breakpoint (needs verification at phone width).

- **U-07** (low, open). Evidence: Application/Formatting/PriceFormatting.cs:10-16 (invariant culture); Pages/Settings.razor:16
  (discloses this); Pages/Home.razor:95 (literal "$"). Issue: numbers and dates look the same in every language. The text
  discloses it, so this is a gap, not a fault. Suggestion: offer a number-format option in Settings, or format for display in
  the UI culture only.

- **U-08** (low, open). Evidence: Components/LanguageSelector.razor:47 (`forceLoad: true`). Issue: a language change reloads the
  whole application, which resets simulator inputs and stops live streams. Suggestion: apply the new culture in place and
  re-render; if that is too costly, say so beside the selector.

- **U-09** (low, open). Evidence: Pages/Home.razor:192 (`<AssistantChat />` after the signal list). Issue: the assistant is below
  the tables and the signals, so it is easy to miss. Suggestion: add an anchor link in the page header, or move the assistant to
  its own page.

- **U-10** (medium, open; needs verification). Evidence: Pages/AiModel.razor:61 (`@((int)(_progress * 100))%` in the text) and
  :63 (`width: @(_progress * 100)%` in the style). Issue: the double is written with the current culture, so in comma-decimal
  browsers the width may read "12,5%" and the bar may not draw. Pages/LivePrices.razor:116 formats with the invariant culture.
  Suggestion: format with the invariant culture, and check in a German or French browser.

- **U-11** (low, open). Evidence: Layout/MainLayout.razor:40 (fixed "2026" in the footer, English text); wwwroot/index.html:26-27
  (English error text). Suggestion: compute the year at build time, and localise the host panel with the language stored in
  Program.cs (the host page loads before the translations).

- **U-12** (low, new). Evidence: Pages/Home.razor, the "Latest candle" tile ("Most recent trading day"); Pages/PriceHistoryPage.razor,
  the same wording in the "Latest candle" tile. Issue: the market trades every day, and the figure is the last UTC daily candle,
  so "trading day" suggests an exchange session. Suggestion: "Latest daily candle (UTC day)".

### Accessibility

- **A-01** (medium, open). Evidence: Pages/Simulator.razor:328-388 (equity chart: no summary, no table). Pages/Economy.razor:125-200
  (overlay chart: no summary and no table; the correlation table at :213 covers only the correlations). The coin page
  (CoinDetail.razor:94 and :127-157), market cap (MarketCap.razor:97) and forecast (ForecastPage.razor:141-170) have one.
  The shared table component Components/ChartDataTable.razor exists but no page uses it (see C-19). Suggestion: add a summary
  sentence (latest value, range, change) to the simulator and economy charts, and wire ChartDataTable into both.

- **A-02** (medium, open). Evidence: `EnableMouseWheelZooming="true"` at Pages/CoinDetail.razor:107, Pages/LivePrices.razor:183,
  Pages/MarketCap.razor:111 and Pages/Economy.razor:155. Hints that say "Drag or scroll" at CoinDetail.razor:89,
  LivePrices.razor:165, MarketCap.razor:88 and Economy.razor:121. Issue: zoom and pan are mouse-only, and the wheel zoom takes
  over page scrolling. Suggestion: make the range buttons the keyboard route, turn wheel zoom off or require a modifier key, and
  say in the hint which keys work (needs verification of Syncfusion keyboard support).

- **A-03** (medium, open). Evidence: Components/DataSourceCredit.razor:9 and Components/LanguageSelector.razor:18 use
  `text-warning`. The bundled Bootstrap sets `--bs-warning: #ffc107`, and wwwroot/css/app.css has no override. Issue: the
  ratio on the white surface is about 1.6:1 (calculated from the stored colours, not measured), below 4.5:1 for small text.
  Suggestion: use a darker amber for text, or body-coloured text with an icon; check with an automated contrast tool.

- **A-04** (medium, open). Evidence: Pages/Regulation.razor:44-46 (`role="img"` on the SVG map), :51-56 (one focusable
  `role="button"` path per country with a `<title>` summary). Keyboard Enter and Space select a country (:124-128). Issue: the
  children of an `img` may be flattened by assistive technology, and keyboard users must tab through about 175 paths to reach
  the table. The selected row is not scrolled into view (no `scrollIntoView` in the code). Suggestion: make the map
  `aria-hidden` and rely on the table, or use a list of buttons; show the selected country's summary beside the map; scroll the
  selected row into view (needs verification with a screen reader).

- **A-05** (medium, open). Evidence: Pages/PriceHistoryPage.razor:124-148 (`role="table"` on divs with `aria-rowcount`, header
  spans, and `Virtualize` rows as `role="row"` divs). Issue: screen readers see only the rendered rows, and the rows have no
  `aria-rowindex`. Suggestion: use a real table with paging (as the coin page does), or add `aria-rowindex` to each row
  (needs verification).

- **A-06** (low, open). Evidence: wwwroot/css/app.css:1410-1413 (`.history-grid`, fixed height, `overflow: auto`);
  Pages/Regulation.razor:68 (`max-height: 32rem; overflow-y: auto`); Pages/Simulator.razor, the trades table (about :402,
  `max-height: 420px; overflow-y: auto`). Suggestion: add `tabindex="0"` and a label to each scroll region, or remove the inner
  scroll (needs verification in Chromium).

- **A-07** (low, open). Evidence: Pages/Simulator.razor:167 (run error, `alert alert-danger`, no role); Pages/AiModel.razor:71 and
  :76 (no role). The export errors do have it (Pages/Simulator.razor:396, Pages/PriceHistoryPage.razor). Suggestion: add
  `role="alert"` to every error alert.

- **A-08** (low, partly fixed). Evidence: the optimiser table (Pages/Simulator.razor, about :170-180) and the trades table
  (about :402-416) have no caption; their headers have no scope. Pages/LivePrices.razor:208-214 has scopes but no caption.
  Suggestion: add a visually hidden caption and `scope="col"` to every table, as the compare table does (Simulator.razor, the
  compare table).

- **A-09** (low, open). Evidence: Pages/Home.razor:80-81 (headers "Next buy" and "Next sell" with the explanation only in `title`);
  the same text is in the visible paragraph under the table, so the information is present. Pages/MarketCap.razor:57 (share
  bar segment title, inside the `aria-hidden` block). Suggestion: keep the visible paragraph as the explanation and drop the
  tooltip where it duplicates it.

- **A-10** (low, open). Evidence: wwwroot/index.html:19-23 (loading graphic with no text or role); :26-30 (the dismiss control is a
  glyph with no accessible name). Suggestion: add `role="status"` with localised text to the loader, and make the dismiss
  control a button with a name.

- **A-11** (low, open). Evidence: Pages/Settings.razor:111, :136, :161, :186, :211 and :236; Pages/LivePrices.razor (the source
  link at the foot of the page); Components/DataSourceCredit.razor:5; Pages/Regulation.razor (the source link below the table);
  Pages/Disclaimer.razor:74-75. Suggestion: add visually hidden "(opens in a new tab)" text to each link.

- **A-12** (low, open; carried from the previous review, not re-checked this round). Evidence: candle colours at
  Pages/CoinDetail.razor:118-119; market share palette at Pages/MarketCap.razor:66 (`SharePalette`; red and green next to each other);
  map status colours at Pages/Regulation.razor:137-140 (the legend and table carry the words). Suggestion: add a pattern or
  label to the chart encodings, and choose a palette that separates for colour-blind users.

- **A-13** (low, open). Evidence: Pages/Settings.razor:19-33 (tab buttons with click handlers only; no key handler in the file).
  Issue: the tab roles promise arrow-key navigation that does not work. Suggestion: implement the ARIA tab pattern with a roving
  tabindex, or use a segmented button group.

- **A-14** (medium, new). Evidence: Pages/Simulator.razor:132, :134 and :161 (the Optimise, Run and stale-banner Run buttons are
  disabled while `FieldErrors.Count > 0`). Invalid fields get the `is-invalid` class and a `invalid-feedback` line (the
  `InputClass` and `FieldError` helpers in the code block from :438). No `aria-invalid` or `aria-describedby` appears in any
  .razor file (searched). Issue: a screen reader user is not told which field is invalid, or why the buttons are disabled.
  Suggestion: add `aria-invalid` and `aria-describedby` to each invalid input, and a short line by the buttons that says what to
  fix; or keep Run enabled and show the errors when it is pressed.

### Functionality (missing or possible features)

- **F-01** (medium, open). Evidence: Pages/PriceHistoryPage.razor, the Source list (about :81-86) is built from
  `DataSourceSelection.HistorySources(settings)` (set in OnInitializedAsync, about :180); Application/Prices/DataSourceSelection.cs:13-15
  returns only the active daily source. Issue: the page cannot switch between daily sources. Suggestion: list all three daily
  histories on the page, and show the difference between sources for a chosen day.

- **F-02** (medium, open; in progress). Evidence: Domain/Forecasting/ForecastBacktest.cs:13-20 (a record with no producer);
  CryptoDashboard.Infrastructure.Tests/ForecastBacktestTests.cs:26-53 (tests a `Backtest` method that does not exist, see T-13);
  Pages/ForecastPage.razor:20 and :89 (forecast and band only); Application/Forecasting/IPriceForecaster.cs:7-15 (the port returns
  only the forecast). Issue: the record and its tests exist, but nothing computes the backtest and the page shows no accuracy.
  Suggestion: implement `Backtest` in MlNetPriceForecaster, and show the mean error, the no-change baseline and the share of
  closes inside the band beside the forecast.

- **F-03** (medium, open). Evidence: Domain/Simulation/StrategyOptimizer.cs:12-18 (global optimum over the full period) and :103-104
  (ranking by final value); Pages/Simulator.razor:139 and :206 (disclosed as fitted to the same history). The new
  Domain/Simulation/SimulationRun.cs:110-148 has the same in-sample design. Issue: the "Optimise parameters" button invites
  overfitting. Suggestion: optimise on the first part of the period and report the rest as out of sample; keep the in-sample
  table but label it as such.

- **F-04** (medium, open). Evidence: Infrastructure/Assistant/BrowserGeminiNano/GeminiNanoPrompt.cs:37 (the English prompt, in
  the same file as the instructions); wwwroot/js/gemini-nano.js:8-11 (English input and output); Presentation/Localization/
  Languages.cs (six interface languages). Issue: the interface offers six languages and the assistant answers in English only,
  and the panel does not say so. Suggestion: state "answers in English" in the chat panel; localise the prompt later if needed.

- **F-05** (medium, open; needs verification). Evidence: Components/AssistantChat.razor:128 (`ResponseStopped` cancels the .NET
  token); wwwroot/js/gemini-nano.js:83 (`session.prompt(fitted)` takes no abort signal). Issue: the .NET await stops, but the
  Prompt API call may keep running until it finishes. Suggestion: pass an `AbortController` signal from JavaScript into the
  prompt call, and show "Stopping" until the call returns.

- **F-06** (low, open). Evidence: Domain/Simulation/TradeSimulator.cs:56-59 (the first day always buys, whatever the strategy's
  first decision is); Pages/Simulator.razor:25 (disclosed: "the portfolio starts with the initial buy"). Issue: the first trade
  may not be a strategy signal, which affects the comparison. Suggestion: start flat when the first decision is flat, or explain
  the forced start beside the result.

- **F-07** (low, open). Evidence: Pages/Simulator.razor:188-216 (four measures: final value, total return, versus buy and hold,
  max drawdown). Suggestion: add time in market, annualised return and the number of winning trades.

- **F-08** (low, open). Evidence: Domain/Simulation/StrategyOptimizer.cs:103-104 (ranked by final value, ties to fewer trades).
  Suggestion: offer a risk-aware ranking, for example return divided by max drawdown, as an option.

- **F-09** (low, open). Evidence: Pages/Home.razor, the trigger cells (about :100-145; levels and explanations, no copy or alert
  control). Suggestion: add a copy button per trigger; consider price alerts later as a separate feature.

- **F-10** (low, open). Evidence: wwwroot/index.html (no manifest link, no service worker; searched); wwwroot/icon-192.png is
  present and nothing references it (searched). Suggestion: add a web app manifest that uses the existing icons.

- **F-11** (low, open). Evidence: Pages/PriceHistoryPage.razor, controls (about :70-93: coin, source, order and export only).
  Suggestion: add "from" and "to" date inputs, following the simulator's date pattern (Pages/Simulator.razor, the From and To fields).

- **F-12** (low, open). Evidence: Pages/Settings.razor, the realtime radio group (about :117-140); Application/Prices/
  DataSourceSelection.cs:17-19 (one realtime source). Suggestion: a comparison view can come later; the live service already
  supports several sources (Application/Prices/LivePriceService.cs, the feed list).

- **F-13** (low, open). Evidence: Domain/Economy/EconomicSources.cs (one FRED source per series); Pages/Settings.razor, one radio
  group per economic series (about :146-217). Suggestion: show the source as a fixed credit, or add a second source.

- **F-14** (low, open). Evidence: Pages/Economy.razor (no export control; searched); Pages/PriceHistoryPage.razor (CSV and Excel
  export). Suggestion: add CSV export for the economic series and the market cap table, using the existing export helpers.

- **F-15** (low, open). Evidence: Application/Prices/LivePriceService.cs:110-124 (history is kept only for symbols that keep
  streaming); Pages/LivePrices.razor (subscribe on each visit; streams stop when the page is left). Suggestion: keep a
  session-level history per symbol, bounded by `HistoryLength` (300, LivePriceService.cs:27).

### Architecture and code design

- **C-01** (medium, open; in progress). Evidence: Pages/Simulator.razor is 1,090 lines; its code block (from :438) holds state,
  strategy construction, the run and optimise logic, URL sync and formatting. The run logic now also exists in
  Domain/Simulation/SimulationRun.cs:74-148, which no page calls (see C-19). Suggestion: make the page call SimulationRun, then
  move the rest of the logic into a view model with tests, and keep the markup in components.

- **C-02** (medium, open; in progress). Evidence: the coin list is still written out in Infrastructure/Prices/EmbeddedPriceHistory.cs:15-23,
  CryptoUpdater/Program.cs:64, Application/Prices/DisplayedCoins.cs:12, Application/Prices/CirculatingSupply.cs:17-25,
  Domain/Simulation/OptimalDefaults.cs:22-29 and .github/workflows/ci.yml (the embedded-file check). Domain/Prices/CoinCatalogue.cs
  is the new single list, and Infrastructure.Tests/CoinCatalogueTests.cs checks that the tables agree; no production code reads the
  catalogue yet. Suggestion: point each table at CoinCatalogue and keep the test.

- **C-03** (medium, open). Evidence: Domain/Simulation/TradingSignals.cs:109 (`RsiAfter(...) > (double)rsi.Overbought`) and :118
  (`< (double)rsi.Oversold`); Domain/Simulation/TradingStrategies.cs:116 (`rsi[i] < oversold`) and :120 (`rsi[i] > overbought`).
  Issue: the RSI decision is written twice and can drift apart. Suggestion: expose the decision step from the RSI strategy and use
  it for both.

- **C-04** (medium, open). Evidence: App.razor (router only; no `ErrorBoundary`); wwwroot/index.html:26-30 (generic panel); a
  search of the source found no `ErrorBoundary`, `ILogger` or `LogError`. Issue: an exception on a page shows the generic panel or
  nothing, and no detail reaches the console beyond the framework's. Suggestion: wrap the page body in an `ErrorBoundary` with a
  localised message, and log through `ILogger` to the console.

- **C-05** (low, open; in progress). Evidence: the ranges are still defined on four pages (Pages/CoinDetail.razor:171-179;
  Pages/MarketCap.razor:187-195; Pages/Simulator.razor, `Ranges` in the code block; Pages/Economy.razor:277-288, in years).
  Presentation/Charts/ChartRange.cs:7-44 and ChartWindow (:47-72) are the new shared type and have tests, but no page uses them.
  Suggestion: switch the pages to ChartRange and remove their copies.

- **C-06** (low, open). Evidence: Pages/LivePrices.razor:284-591 (about 300 lines of derived state: ReadLatest :368, BuildChart :402,
  BuildRows :444). Only the service is unit-tested (Application.Tests/LivePriceServiceTests.cs). Suggestion: move the derived state
  into a view model with tests.

- **C-07** (low, open). Evidence: Application/Prices/LivePriceService.cs:201 (`Changed` raised in the tick path), :263 and :283
  (raised under the lock taken in Subscribe, Restart and Stop). Suggestion: raise the event after the lock is released.

- **C-08** (low, open). Evidence: Presentation/Localization/Loc.cs (Strings); Application/Localization/Messages.cs (Messages, a second
  catalogue); Presentation.Tests/LocalizationTests.cs:90-110 checks Strings only; Application.Tests/MessagesTests.cs tests
  lookups, not key parity. Suggestion: add a key-parity test for Messages too.

- **C-09** (low, open). Evidence: Components/AssistantChat.razor:15 (`_availability != "available"`);
  Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs:16 (returns the string "available"). Suggestion: use an enum.

- **C-10** (low, open). Evidence: Domain/Prices/CoinPrice.cs:10 (`CoinSymbol => Symbol.Replace("USDT", "")`); the USD-quoted feeds
  keep the USDT name in their symbols (Infrastructure/Prices/WebSockets/UsdPairs.cs:9-14). Suggestion: store the quote currency
  with each source and coin, not inside the symbol.

- **C-11** (low, open). Evidence: Application/Prices/ActiveDailySource.cs:9-11 (settable `Name`, registered as a singleton);
  Components/AssistantChat.razor:95 (the chat writes the name before each question). Suggestion: pass the source name into
  `AskAsync`, or build the tools per call, and remove the mutable holder.

- **C-12** (medium, open; needs verification of the Syncfusion view). Evidence: Components/AssistantChat.razor:79-125
  (`OnPromptRequested` has no guard on `_busy`; one `_cancellation` field; the `finally` at :122-125 disposes whatever field is
  there). Issue: a second prompt while a response runs would replace the first request's cancellation source and clear the wrong
  state. Suggestion: ignore or queue prompts while `_busy`, and disable the prompt input while busy (needs verification).

- **C-13** (low, open). Evidence: Pages/LivePrices.razor:327 (`DisplayedCoins.Selected(PriceHistory.Coins, ...)`, the daily Yahoo
  list); the realtime source is chosen separately (Pages/Settings.razor, realtime group). Issue: the two lists are equal today, so
  nothing is visibly wrong, but the rule is implicit. Suggestion: state the rule in a comment, or use the realtime source's own list.

- **C-14** (low, open). Evidence: Pages/PriceHistoryPage.razor, the field `private CoinHistory _coin = null!;` and its use in the
  markup (the "Latest candle" and heading lines) when no source is found. Issue: `HistorySources` is empty only for an unknown
  setting (DataSourceSelection.cs:13-15), so this is unlikely (needs verification of reachability). Suggestion: make `_coin`
  nullable and guard the markup.

- **C-15** (low, open). Evidence: CryptoDashboard/Program.cs:45-62 (the browser-language fallback is inside the `try`, so a
  `JSException` from the language module skips it); the comment in the `catch` says the texts are translated either way.
  Suggestion: fall back to the browser languages in the `catch` too, and correct the comment.

- **C-16** (low, open). Evidence: CryptoUpdater/Program.cs:288 (`File.Create` before writing) and :398 (same for FRED files).
  Issue: an interrupted run can leave a truncated file. Suggestion: write to a temporary file and move it into place.

- **C-17** (low, open). Evidence: Infrastructure/Prices/WebSockets/WebSocketRealtimeFeed.cs:44-58 (the backoff is reset right after
  the subscription is sent, line 58). Issue: a socket that opens and closes at once reconnects about every second. Suggestion:
  reset only after the first message, and cap the retries (needs verification).

- **C-18** (medium, new). Evidence: two `DataFreshness` classes in the same assembly: Application/Formatting/DataFreshness.cs:4-13
  (`IsStale(DateOnly, DateOnly)`) and the untracked Application/Prices/DataFreshness.cs:4-15 (`IsStale(DateOnly?, DateOnly)`).
  Two CSV exporters for the trades: Application/Simulation/SimulatedTradesExport.cs:8-47 (the page uses it; has a Coin column) and
  the untracked Application/History/SimulationTradesExport.cs:8-38 (other headers, no Coin column, other argument order). Their
  tests are SimulatedTradesExportTests (tracked) and DataFreshnessAndTradesExportTests (untracked). Issue: the same rule and the same
  export exist twice with different signatures, so a page and a test can use different versions. Suggestion: keep one of each
  (the tracked ones are in use), and move the test cases to it.

- **C-19** (medium, new). Evidence: work that is not connected to any caller (search of the working tree, excluding bin and obj):
  Domain/Simulation/SimulationRun.cs:74-148 (run, period and optimise logic; the simulator page still has its own copies in its
  code block from :438); Domain/Prices/CoinCatalogue.cs:11-25 (no production caller; the lists in C-02 are still in use);
  Presentation/Charts/ChartRange.cs (no page; see C-05); Presentation/Components/ChartDataTable.razor and ChartDataSeries.cs (no
  chart uses the table, so A-01 is unchanged); Presentation/Components/FreshnessNotice.razor (Pages/Home.razor:24-27 and
  Pages/PriceHistoryPage.razor:27-29 repeat its markup inline); CryptoUpdater/UpdaterRules.cs (see T-15). Issue: the new files point
  the right way, but without callers they add duplicates and tests of code the app does not run. Suggestion: wire each one in its
  own change, delete the old copy in the same change, and add tests only with a caller.

- **C-20** (low, new). Evidence: Pages/Simulator.razor:439 declares a private nested `enum StrategyKind`, while
  Domain/Simulation/SimulationRun.cs:6 declares a public `StrategyKind` in the namespace the page imports (Simulator.razor:11).
  Issue: once the page uses SimulationRun, the nested enum shadows the domain type. Suggestion: delete the nested enum when wiring.

- **C-21** (low, new). Evidence: CryptoUpdater/UpdaterRules.cs:59 (a comment about the FRED series sits above `YahooTicker`);
  `YahooTicker` (:61-64) and `CoinbaseProduct` (:66-70) are the same code with different comments. Suggestion: one function for
  the USD pair, with a name that says so; fix the comment.

- **C-22** (low, new). Evidence: Presentation/Charts/ChartRange.cs:59-71 (`ChartWindow.StartIndex` returns 0 both when the range
  covers all data and when no point is inside the range). In the second case the chart shows every point rather than the range.
  Suggestion: return a value that the caller can tell apart, and add a test for a series that ends before the range starts.

### Data and price history

- **D-01** (high, open). Evidence: the Volume column is labelled "USDT" on Pages/Home.razor:79, Pages/CoinDetail.razor:138,
  Pages/PriceHistoryPage.razor:135 (and the other volume cells). CryptoUpdater/Program.cs:449 (Binance writes kline index 5, the
  base-asset volume) and :518 (Coinbase candle index 5, base volume). Committed BTC row for 2026-11-29: Yahoo 22,356,818,000;
  Binance 18,292.15978; Coinbase 7,033.78710941. The Binance and Coinbase figures are base-asset quantities; the Yahoo figure is
  much larger, which suggests a USD amount (both need verification against each provider's documentation). Issue: one column, three
  units, and the header says USDT for all. Suggestion: label the unit per source, or show quote volume (volume times close) for all
  sources, computed in the Domain.

- **D-02** (medium, open). Evidence: committed files differ in depth: Yahoo BTC from 2014-09-17; Yahoo ETH, XRP, ADA and DOGE from
  2017-11-09; Yahoo SOL from 2020-04-10; Binance from 2020-01-01 for most coins; Coinbase ADA from 2021-03-18, DOGE from 2021-06-03,
  SOL from 2021-06-17 (CryptoUpdater/Program.cs:68-87 for the Yahoo start days). Settings shows no start date for any source
  (Pages/Settings.razor, the daily source group). Issue: switching source silently changes the period that the charts, the market
  cap and the simulator cover. Suggestion: show the first date of each source beside its name, and say so on the Settings page.

- **D-03** fixed (see Resolved).

- **D-04** (medium, partly fixed). Evidence: Domain/Simulation/OptimalDefaults.cs:14-15 ("no test checks this yet: a full grid
  search takes about 35 seconds"). The values were refitted in 817a023. CoinCatalogueTests checks only the symbols, and
  Domain.Tests/OptimalDefaultsTests.cs checks shape and bounds. Suggestion: add a script that regenerates the parameters from
  the committed data, and a test that flags a mismatch; document the procedure in the README.

- **D-05** (medium, partly fixed; re-rated from high). Evidence: the disclaimer no longer claims dates (Pages/Disclaimer.razor:32-35).
  Application/Prices/CirculatingSupply.cs:17-25 (values only, no dates, no source); the dated type `DatedSupply` (:4) backs a history
  that is empty (:32-33); Pages/MarketCap.razor:173 gives no date for the table. Issue: the table has no as-of date, so a visitor
  cannot tell how current the figures are. Suggestion: store an as-of date and a source per figure, show the date in the table,
  and add a test that flags figures older than a set age.

- **D-06** (medium, open). Evidence: Application/Prices/CirculatingSupply.cs:27-33 (`History` is empty); Pages/MarketCap.razor:91-94
  (the message) and :99-100 (the chart container and SfChart are rendered even when there is no history). Suggestion: add dated
  supply figures for at least the top coins; until then, hide the empty chart and keep the message.

- **D-07** (low, open). Evidence: Application/Prices/MarketCapitalization.cs:85-103 (the history uses only days on which every
  counted coin has a candle, via `IntersectWith`). Issue: latent until D-06 is fixed. Suggestion: show the start date of the total,
  or count days where at least one coin has data and label the partial coverage.

- **D-08** (medium, open). Evidence: CryptoUpdater/Program.cs:202 (`return failures == 0 ? 0 : 1`); .github/workflows/update-prices.yml
  (the commit and pull-request steps run only after the updater succeeds); README.md:65-67 (documented). Issue: a stated choice, but one
  failed fetch discards the successful updates for every symbol. Suggestion: commit the files that succeeded and report the failures
  separately, or open the pull request with a failure note.

- **D-09** (low, open). Evidence: CryptoUpdater/Program.cs:115 (30-second timeout); :128-172 (one attempt per symbol and source);
  :139, :155 and :171 (fixed 500 ms delays). Suggestion: retry each request two or three times with a backoff before counting a failure.

- **D-10** (medium, open). Evidence: Infrastructure/Regulation/CryptoRegulationData.cs:3-8 (the survey is described as compiled from
  public sources; the class summary says "each entry is a snapshot" with no date); :23 ("A 2025 law ... is being put in place") and
  :34 ("The ban was lifted in 2024"). Pages/Regulation.razor:18-22 says the summaries are a snapshot, with no date shown. Issue: a
  visitor cannot tell how current a country's status is. Suggestion: add an as-of date to the survey and show it on the page, and a
  review date per country.

- **D-11** (low, open). Evidence: Infrastructure/Prices/PriceHistoryCsv.cs:10-20 (`ParseLine` throws on any malformed line);
  Infrastructure/Prices/EmbeddedPriceHistory.cs:74-84 (the exception breaks the whole source). Suggestion: skip and count bad lines,
  and show a data warning.

- **D-12** (low, open). Evidence: Infrastructure/Prices/EmbeddedPriceHistory.cs:76-80 (`continue` when the resource is missing);
  .github/workflows/ci.yml, the embedded-file step (checks the names in the binary only). Suggestion: fail the build when an expected
  file is missing or empty.

- **D-13** (low, open; needs verification). Evidence: CryptoUpdater/Program.cs:603-608 (`(float)value`, then the shortest round-trip
  string). The Yahoo volume goes through the same path. Issue: the 32-bit float may not recover the intended decimals for large or
  precise values. Suggestion: parse the Yahoo JSON numbers as `decimal` where the text is available, or test the conversion against
  known values.

- **D-14** (medium, new). Evidence: the stale-data warning appears on two pages only: Pages/Home.razor:24-27 and
  Pages/PriceHistoryPage.razor:27-29 (both use the rule with `DateTime.UtcNow` inline). The Simulator, Forecast, Market cap, Coin and
  Economy pages show figures from the same embedded data with no warning (searched for DataFreshness and stale in the pages).
  Suggestion: show FreshnessNotice (untracked, see C-19) on each page that uses daily prices, or in the layout for the selected
  source, and inject the clock so the rule can be tested.

- **D-15** (low, new; product decision). Evidence: Application/Formatting/DataFreshness.cs:7-13 (three days; the copy in
  Application/Prices/DataFreshness.cs uses the same value). Candles are normally one day old, and the updater is hourly, so a
  stopped updater can go two days unreported. Suggestion: consider a two-day threshold, and state the rule on the page.

### Performance

- **P-01** (medium, open; needs measurement). Evidence: Domain/Simulation/StrategyOptimizer.cs:25 (`YieldEvery = 100`) and the
  yield at about :91-96; the grids (about 2,605 SMA and 1,421 RSI sets, counted from the code, about 4,026 in total); Pages/Simulator.razor
  (the optimise button is disabled while running and there is no cancel; `AutoOptimizeAsync` passes no cancellation token). The
  Domain now has a cancellable `SimulationRun.OptimizeAsync` (SimulationRun.cs:110-148) that no page uses. Suggestion: measure on a
  mid-range laptop and a phone; wire in the cancellation token and a cancel button; reduce the grid or run a coarse pass first; or
  move the search to a Web Worker.

- **P-02** (medium, open). Evidence: Pages/ForecastPage.razor:35 and :45 (`@bind:after="Recalculate"`); Recalculate (:221-224) calls
  `Forecaster.Forecast` on the UI thread; Infrastructure/Forecasting/MlNetPriceForecaster.cs:54-93 (each call trains; a horizon
  change retrains the same model). The "Training" banner (:55-57) is shown only for the first load, not for later changes.
  Suggestion: cache the trained model per coin and reuse it across horizons; show a busy state for every change (needs measurement).

- **P-03** (medium, open). Evidence: Application/Prices/LivePriceService.cs:201 (`Changed` per tick); Pages/LivePrices.razor:466-470
  (re-read and re-render per tick); BuildChart (:402, up to 300 points); BuildRows (:444, 50 rows); RunClockAsync (:472-482, a
  re-render every second). Suggestion: coalesce updates to two to four per second, keep the clock separate, and update the chart
  series in place where Syncfusion allows (needs measurement at high tick rates).

- **P-04** (medium, open). Evidence: CryptoDashboard.Infrastructure/CryptoDashboard.Infrastructure.csproj:12 (Microsoft.ML 6.0.0); the
  embedded price and economic files total about 1.05 MB compressed (measured earlier). Issue: all data and the ML.NET package are in the
  single WebAssembly download, with no lazy loading. Suggestion: measure the published download first; then lazy-load the forecast
  assembly on the forecast page, or serve the price files as static assets (needs measurement).

- **P-05** (low, open). Evidence: Pages/CoinDetail.razor:96; Pages/MarketCap.razor:100; Pages/Simulator.razor (the SfChart key, about
  :328); Pages/Economy.razor:125. Charts are recreated on each range or run change, which resets zoom. Suggestion: update the series in
  place where Syncfusion allows, or keep the chart key only for changes that need a new chart.

- **P-06** (low, open; needs measurement). Evidence: wwwroot/js/gemini-nano.js:164-178 (a loop that calls `measureContextUsage` for each
  line removed, at :170). Suggestion: drop lines in larger steps, or binary-search the cut point.

- **P-07** (low, new; needs measurement). Evidence: Presentation/Components/ChartDataTable.razor:54 (`OnParametersSet` rebuilds the rows
  on every parent render, even while the table is closed) and :61-78 (one array per date). Suggestion: build the rows when the table
  opens, and again only when Series changes.

### Security and privacy

- **S-01** (medium, open; latent). Evidence: CryptoDashboard/Configuration/GeminiNanoConfiguration.cs:21 (reads `ApiKey` from the same
  section as the public file); Infrastructure/Assistant/GeminiNanoSettings.cs:33 (`ApiKey` property, with a warning in its comments);
  Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs:36 (sends it as a bearer header). The shipped wwwroot/appsettings.json has no
  `ApiKey` (checked; no value shown here). Suggestion: remove the `ApiKey` property from the browser build, or move the HTTP
  transport behind a server-side proxy.

- **S-02** (medium, open; needs verification of the licence terms). Evidence: the "Write Syncfusion license key" step in
  .github/workflows/ci.yml and deploy.yml writes the key into the published `wwwroot/appsettings.json`; the CI artifact `site`
  keeps that folder for seven days (ci.yml, the upload step); deploy-azure.yml writes it the same way. The key in the repository is
  empty (checked; the value is not reproduced here). Issue: anyone who can read the site or the artifact can read the key, and the
  licence terms for that are not checked here. Suggestion: check the licence terms; if the key must stay private, register it at
  build time and keep it out of the uploaded artifact; if public use is allowed, say so in the README.

- **S-03** (medium, open). Evidence: .github/workflows/update-prices.yml:13-17 (`contents`, `pull-requests` and `actions` write for
  the whole job); the job creates the branch, the pull request, the auto-merge and the deploy run. Issue: a bad download or a
  compromised step reaches the live site without a reviewer. Suggestion: split the job: one step with `contents: write` only pushes a
  branch; a separate step with checks or a review merges it; restrict `actions: write` to the dispatch step.

- **S-04** (medium, open; needs verification). Evidence: Infrastructure/Prices/EmbeddedPriceHistory.cs (describes the sources);
  Pages/Disclaimer.razor:24 (use is "subject to the terms of use of the selected source", with no list). Issue: the files are
  redistributed in a public repository and on the site; whether each provider's terms allow this is not checked here. Suggestion:
  review each provider's terms, list them with links on the disclaimer page, and add the required attribution.

- **S-05** (low, open). Evidence: Components/AssistantChat.razor:118 (`exception.Message` shown to the visitor); Pages/AiModel.razor:194
  (download error); the export catch blocks in Pages/PriceHistoryPage.razor (`ex.Message`); Pages/Simulator.razor (`ex.Message` in the
  run catch); Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs:44-46 (includes up to 300 characters of the endpoint's reply).
  Suggestion: show a localised generic message, and log the detail to the console.

- **S-06** (low, open). Evidence: Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs:11 (`Description` includes the endpoint);
  Components/AssistantChat.razor (the description is shown in the panel); Pages/AiModel.razor (the same). Suggestion: show the host
  name only.

- **S-07** (low, open). Evidence: wwwroot/index.html (no Content-Security-Policy; the Syncfusion script at :31 is local and has no
  integrity attribute); wwwroot/js/analytics.js (the tag manager script is loaded without integrity). Suggestion: add a CSP meta tag
  with explicit sources, and test the app under it; GitHub Pages cannot send headers.

- **S-08** (low, open). Evidence: .github/workflows/ci.yml, deploy.yml, deploy-azure.yml and update-prices.yml pin actions to major
  version tags (for example `actions/checkout@v7`). Dependabot already checks GitHub Actions weekly (.github/dependabot.yml).
  Suggestion: pin to full commit SHAs, and let Dependabot update them.

- **S-09** (low, open). Evidence: Presentation/Services/SettingsStore.cs (localStorage key for settings), LanguageStore.cs and
  AnalyticsConsent.cs (one key each); Pages/Settings.razor has per-tab resets only (searched; no clear-all control). Suggestion: add a
  "Clear saved data" control that removes the three keys, with a confirmation.

- **S-10** (low, open). Evidence: Infrastructure/Prices/Binance/BinanceRealtimeFeed.cs, Coinbase/CoinbaseRealtimeFeed.cs and
  Kraken/KrakenRealtimeFeed.cs (direct WebSocket endpoints from the browser); Pages/LivePrices.razor:276 says what happens without a
  tick, but nothing says that the exchange sees the visitor's connection; Pages/Disclaimer.razor does not mention it. Suggestion: one
  sentence on the live page or the disclaimer.

- **S-11** (low, open). Evidence: Services/AnalyticsConsent.cs:49-61 (`ChooseAsync` sets the choice and applies it even when the
  storage write fails, `stored = false`); Components/AnalyticsNotice.razor:24-34 (`Allow` and `Decline` ignore the returned flag and
  hide the notice). Issue: a visitor who could not be stored is not asked again this visit, and analytics may have loaded.
  Suggestion: apply the choice only when it was stored, and show the save-failed message as LanguageSelector does
  (Components/LanguageSelector.razor:16-19).

- **S-12** (low, open; needs verification). Evidence: Pages/AiModel.razor:18 ("your questions and the prices never leave this device").
  The claim depends on Chrome's implementation, which was not checked. Suggestion: say the model runs in this browser and link to
  Chrome's documentation on the built-in AI.

- **S-13** (low, open). Evidence: Application/Settings/AppSettings.cs:50-62 (`Normalize` trims and upper-cases the coin symbols and
  does not check them against the known list); the symbols reach the WebSocket URL and subscription messages
  (Infrastructure/Prices/Binance/BinanceRealtimeFeed.cs; Coinbase/CoinbaseRealtimeFeed.cs; Kraken/KrakenRealtimeFeed.cs). The pages
  filter through DisplayedCoins, so the normal UI path is safe. Suggestion: keep only known symbols in `Normalize`.

- **S-14** (low, open). Evidence: Pages/Home.razor:20 (`(MarkupString)F(...)` with an HTML link inside a translation). Issue: a
  translation that contained markup would be injected unescaped. The resource files are project files, so the risk is low.
  Suggestion: build the link in Razor around a translated fragment, or escape the translated text.

- **S-15** (medium, new; needs verification of the licence terms). Evidence: Infrastructure/Regulation/CryptoRegulationData.cs:5-8
  (compiled from public sources, with the Law Library of Congress world survey as the reference); Presentation/Maps/WorldCountries.cs:1-3
  (generated from the Natural Earth 110m country outlines). THIRD-PARTY-NOTICES.txt mentions neither (searched for Natural Earth,
  Congress and survey: no match). Pages/Disclaimer.razor:17-49 has no section for the regulation data. Issue: the regulation page
  links to its source (Pages/Regulation.razor, the source link below the table), but the notices and the disclaimer do not record the
  terms or the attribution. Suggestion: check each source's licence; add entries to THIRD-PARTY-NOTICES.txt, and to the copies in
  wwwroot/legal (the README says these copies must stay identical); add one line on the disclaimer.

### Testing and CI

- **T-13** (high, new; needs verification by building). Evidence: (1) Pages/Home.razor:4-5 (imports) and :26 and :223, and
  Pages/PriceHistoryPage.razor:5, :7, :28 and :219, import both CryptoDashboard.Application.Formatting and
  CryptoDashboard.Application.Prices. Both namespaces define a static class `DataFreshness` (Application/Formatting/DataFreshness.cs:4
  and the untracked Application/Prices/DataFreshness.cs:4). Components/FreshnessNotice.razor:1-4 imports both as well. A name imported
  from two namespaces is an ambiguous reference (CS0104). (2) CryptoDashboard.Infrastructure.Tests/ForecastBacktestTests.cs:32, :35,
  :45 and :52 call `MlNetPriceForecaster.Backtest` and `ForecastRules.BacktestDays`. Neither exists in the tree (searched;
  Application/Forecasting/IPriceForecaster.cs:18-30 has no such member). Issue: this is not built here, but if these files were
  committed, the build with warnings as errors (ci.yml) and the price-update test step (update-prices.yml:58-60) would fail, and the
  Infrastructure test project would not compile. Suggestion: keep one `DataFreshness` (the one the pages need), implement `Backtest`
  or drop its test, and run `dotnet build CryptoDashboard.slnx -c Release -warnaserror` before committing these files.

- **T-14** (medium, new). Evidence: CryptoDashboard.slnx lists the Domain, Application, Infrastructure, Presentation and Scenarios test
  projects, but not CryptoUpdater.Tests. The CI "Test" step and README.md:37 run `dotnet test CryptoDashboard.slnx`, so the 12 updater
  tests never run there. Suggestion: add `CryptoUpdater.Tests/CryptoUpdater.Tests.csproj` under /Tests/ in the solution.

- **T-15** (medium, new). Evidence: UpdaterRules.cs (untracked) duplicates rules that CryptoUpdater/Program.cs still defines: ValidateRows
  (Program.cs:305-346), ParseDecimal (:348), YahooTicker (:412), CoinbaseProduct (:467), FormatDecimalText (:531) and FormatPrice
  (:603). Nothing in Program.cs calls UpdaterRules (searched). The hourly job runs Program.cs, so the tests cover a copy and a fix in
  UpdaterRules changes nothing that is published. Suggestion: make Program.cs call UpdaterRules and delete the copies; keep the tests.

- **T-16** (medium, new; needs verification in the Actions history). Evidence: .github/workflows/update-prices.yml:81-82 says pushes and
  merges made with GITHUB_TOKEN do not start other workflows. The merge is made with that token (:78-79), so the merged data commit has
  no push-triggered CI run: no build with warnings as errors, no browser scenarios, no embedded-file check. The job runs only four unit
  projects (:58-60) and then dispatches deploy.yml directly (:84); deploy.yml:23 lets `workflow_dispatch` through without the CI
  condition. So the site can be published with data that CI never built. Suggestion: run the same build, test and embedded-file checks
  in the update job before the merge; or have the deploy wait for a CI run on the merged commit (for example a reusable CI workflow
  called from both). Correct README.md:58-59 as well (see G-05).

- **T-17** (low, new). Evidence: update-prices.yml:47 (`set -euo pipefail`) and :58-60 (the unit-test loop). One failing test in any of
  the four projects stops every hourly update. This is a deliberate gate, but it ties price publication to unrelated UI tests.
  Suggestion: keep the data tests (Infrastructure and the embedded data) in the update job and rely on CI for the rest, or keep the gate
  and alert on failures.

- **T-18** (low, new). Evidence: CryptoDashboard.Scenarios.Tests/Features/NationalDebt.feature.cs exists in the working tree, with no
  NationalDebt.feature source. The file is git-ignored (`*.feature.cs` in .gitignore). Issue: a local build can use the stale generated
  file, and a clean checkout does not have it. Suggestion: delete the file; the generator recreates files from .feature sources only.

- **T-19** (medium, new). Evidence: no browser scenario or component test covers the regulation page (added in 1c7bdad), the analytics
  notice and consent (b265501), the stale-data warning (Pages/Home.razor:24-27 and Pages/PriceHistoryPage.razor:27-29), or the new shared
  components. Home and PriceHistoryPage read `DateTime.UtcNow` directly (Pages/Home.razor:223, Pages/PriceHistoryPage.razor:219), so the
  freshness rule cannot be tested through the page. Suggestion: add one scenario per feature; inject a clock for the freshness rule.

- **T-01** fixed (see Resolved). Residual: T-16.

- **T-02** fixed (see Resolved). Residual: T-16.

- **T-03** (medium, open). Evidence: the browser scenarios cover nine features and 17 scenarios (CryptoDashboard.Scenarios.Tests/Features/*.feature).
  Not covered: live prices, settings, market cap, regulation, the assistant chat, the exports, the optimiser, and the freshness warning.
  Suggestion: add scenarios for settings (a source change changes the prices), live prices (the no-tick message) and the regulation page.

- **T-04** (medium, open). Evidence: CryptoDashboard.Scenarios.Tests (no accessibility library referenced; no axe calls found by search).
  Suggestion: add an axe-core scan of each page in the Playwright session, failing on serious violations, starting with the home page,
  the simulator and the regulation page.

- **T-05** (medium, open; needs verification). Evidence: CryptoDashboard.Scenarios.Tests/Support/BrowserSession.cs (the browser context is
  created without a viewport option). Suggestion: run the navigation and home scenarios again at a phone width, around 375 px.

- **T-06** partly fixed. CryptoUpdater.Tests exists (12 tests), but it is outside the solution (T-14) and tests a copy of the rules (T-15).
  The parsers in Program.cs (Yahoo, FRED, Binance, Coinbase) and the failure behaviour are still untested.

- **T-07** (medium, open). Evidence: .github/workflows/ci.yml, the embedded-file step (greps six names in the binary; checks file names only);
  CryptoUpdater/Program.cs:260-263 (drops today's candle; nothing checks the committed files). Suggestion: add tests on the embedded resources
  for order, duplicate dates, a minimum row count and the absence of rows dated today; make CI check each expected file.

- **T-08** (medium, open). Evidence: CryptoDashboard.Presentation.Tests (30 test methods, helper classes only; no bUnit package in any
  project file). Suggestion: add bUnit tests for the simulator's validation and stale state, the live page's status text and the price
  history grid.

- **T-09** (low, open). Evidence: Presentation/Services/SettingsStore.cs, LanguageStore.cs and AnalyticsConsent.cs; no test project refers
  to them (searched). Suggestion: test load, save, invalid JSON and storage failure with a fake `IJSRuntime`.

- **T-10** (medium, open). Evidence: Application/Prices/ActiveDailySource.cs and SelectedDailyPriceHistory.cs; the only test that names the
  active source is CryptoDashboard.Application.Tests/DataSourceSelectionTests.cs (HistorySources). Issue: a regression in the source the
  assistant reads would not be caught. Suggestion: test that `SelectedDailyPriceHistory.Coins` follows `ActiveDailySource.Name`, and a
  component test that the chat sets the name from Settings before each question.

- **T-11** (low, open). Evidence: Presentation.Tests/LocalizationTests.cs:90-110 (every key exists and placeholders match; no check that a
  value differs from English). Presentation/Resources/Strings.de.resx has values identical to English (for example "Coin" and "Status").
  Suggestion: keep a reviewed list of allowed identical values and flag the rest.

- **T-12** (low, open). Evidence: .github/workflows/ci.yml (build with warnings as errors; no coverage, no analyzers; no .editorconfig or
  Directory.Build.props in the repository, searched). Suggestion: add coverage reporting and an analyser step.

### Documentation

- **G-01** (medium, open). Evidence: README.md, Deployment section (GitHub Pages only; "Azure" does not appear in the README, searched);
  .github/workflows/deploy-azure.yml (a second deploy on every successful CI run for a push to main). Suggestion: document both targets,
  or remove the one that is not used.

- **G-02** (low, open). Evidence: README.md:93 ("from a button on the panel"); the download button is on the AI model page
  (Pages/AiModel.razor), and the chat panel only links to it (Components/AssistantChat.razor). Suggestion: correct the README.

- **G-03** (medium, open). Evidence: Pages/ForecastPage.razor:20, :89 and :122 ("95%"); README.md:116 and
  Infrastructure/Forecasting/MlNetPriceForecaster.cs:21-23 (the band is recent volatility scaled by the square root of the horizon).
  Issue: the band is called a 95% confidence range, but it is a scaled volatility band and is not calibrated (F-02 would show this).
  Suggestion: call it a volatility band and say how it is derived on the page.

- **G-04** (low, open). Evidence: Pages/Disclaimer.razor:37-40 (forecast section; no mention of the optimal parameters or the live
  connections). The caveat is on Pages/Home.razor and Pages/Simulator.razor. Suggestion: add one sentence to the disclaimer that the
  stored parameters were fitted to the same history, and link to the caveat.

- **G-05** (medium, new). Evidence: README.md:58-59 says the browser scenarios "are not run here; CI runs them on every push to `main`".
  Merges made by the price update do not start CI (T-16). README.md:37 runs `dotnet test CryptoDashboard.slnx`, which leaves out the updater
  tests (T-14). Suggestion: correct both statements once T-14 and T-16 are decided.

- **G-06** (low, new). Evidence: Pages/Disclaimer.razor:17-49 (sections for data, economy, supply, forecast, assistant and analytics); no
  section for the regulation survey. Suggestion: one short section with the source, its snapshot date (D-10) and the attribution (S-15).

## Prioritised next steps

1. T-13: get the working tree to build before anything else is committed. Keep one `DataFreshness`, implement or drop the backtest
   test, add the updater test project to the solution (T-14), and run the build with warnings as errors.
2. D-01: label the Volume unit per source, or show quote volume, after checking each provider's documentation.
3. T-16: put price-update commits behind the same build, test and embedded-file checks, or make the deploy wait for CI on the merged commit.
4. S-02: check the Syncfusion licence terms for the key in the published settings file and the CI artifact, and move the key if it must stay private.
5. D-05: store as-of dates and sources for the supply figures and show them in the market cap table (the disclaimer claim is already corrected).
6. S-15: check the licences of the regulation survey and the map outlines, and add the attribution to the notices and the legal copies.
7. A-03: darken the warning text colour (about 1.6:1 today) and check the contrast with an automated tool.
8. U-01: keep the simulator's edited parameters when the coin changes.
9. D-14: show the stale-data warning on every page that uses the daily prices (FreshnessNotice already exists).
10. F-03: add an out-of-sample period to the optimiser, and label the in-sample results as such.
