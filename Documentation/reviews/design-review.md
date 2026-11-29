# Design review: CryptoDashboard (branch feature/economic-data-sources)

## Summary

CryptoDashboard is a static Blazor WebAssembly site with a clean layering, a useful set of price, economic and simulation pages, and a sound localisation and settings design. The most serious issues are in the data and its presentation, not in the layout. The newest daily candle is written while the day is still open and is then shown as a final close. Six of the stored candles in five of the six Yahoo files have an impossible OHLC relation, and the pipeline publishes them automatically with no content check. The Volume column mixes units across sources under a USDT label. The Settings page says the simulator follows the chosen daily source, but it reads Yahoo data. The simulator also trims candles before its indicators run, which contradicts its own documentation. The forecast page describes the model as singular spectrum analysis, which is wrong. The Home page calls in-sample fitted parameters "optimal" without a caveat. Google Tag Manager loads on every page with no notice. Browser test coverage omits most of the newer pages, and no accessibility checks run.

Findings by severity: high 8, medium 54, low 50, total 112.

By category: Usability 23 (0 high, 10 medium, 13 low); Accessibility 11 (0, 5, 6); Functionality 12 (0, 5, 7); Architecture and code design 10 (0, 5, 5); Data and price history 18 (7, 8, 3); Performance 5 (0, 4, 1); Security and privacy 12 (0, 5, 7); Testing and CI 11 (0, 8, 3); Documentation 10 (1, 4, 5).

## Method and scope

Read in full: the root README; CryptoDashboard/Program.cs; wwwroot/appsettings.json, index.html and the JavaScript helpers (gemini-nano.js, download.js, language.js); every page under Presentation/Pages (including the GeminiNano redirect); MainLayout, App.razor, AssistantChat, DataSourceCredit, Icon, LanguageSelector; Loc.cs and Languages.cs; SettingsStore, LanguageStore, PriceStyle, AppInfo; Domain simulation, strategies, signals, optimal defaults, the price, economy and source definitions; Application AssistantService, LivePriceService, AppSettings, DisplayedCoins, DataSourceSelection, IPriceHistory, MarketCapitalization, CirculatingSupply, PriceFormatting, Messages; Infrastructure embedded history, CSV parsing, the WebSocket base class and the Binance and Coinbase feeds, the OpenAI client, GeminiNanoSettings and the DI registration; CryptoUpdater/Program.cs (whole file); all workflows (ci.yml, update-prices.yml, deploy.yml) and dependabot.yml; the solution file; app.css (targeted greps and the relevant rules).

Read in part: the ML.NET forecaster (its key constants and training method), the Kraken parser, PriceHistoryTools (the tool definitions), the browser Gemini Nano client and prompt builder, GeminiNanoAiModel, the Economy CSV readers, the OpenXML writer, the server Program.cs, the scenario feature files and the test method names (grep only), the resource files (key counts and sampled keys).

Not read in full: the Scenarios step definitions and support code, the bodies of the unit tests, most of app.css, the Gemini Nano prompt parser, and the OpenXML writer. Findings that depend on them are marked needs verification or are not made.

Read-only checks performed: git log and grep; committed data read by piping decompressed files into Python with -I and no files written; cmp of the legal copies; a count of optimizer grid sizes computed from the constants in StrategyOptimizer.cs.

Not run: no build, no test run (including dotnet test --list-tests), no browser, no page rendering, no workflow run, no network calls, no edits, no Git writes. Claims about visual layout, contrast, keyboard behaviour, timing, payload size and hourly workflow history are marked needs verification or needs measurement.

Cross-check with the existing review: several of its claims were reproduced (open candle, OHLC violations, 4,026-simulation count, workflow gaps). Others were not and are not carried over (see G-10).

## Findings

### Usability

- **U-01** (medium) Simulator results do not follow the inputs. Evidence: Presentation/Pages/Simulator.razor:53-89 (amount, fee and period fields have no re-run handler), :36 (coin change only refills parameters), :113 (Run is the only trigger for these fields), :136-137 (previous result stays on screen). Issue: changing the coin, strategy, amount, fee or period fields leaves the old result and charts visible with no stale marker; only the range buttons and date pickers re-run. Suggestion: show a "settings changed, run again" note when inputs differ from the last run; later, re-run on change with a short debounce.

- **U-02** (medium) Simulator input errors are reported after Run, in raw English, and can blank unrelated rows. Evidence: Simulator.razor:132-135 (error banner), :712-717 (all three strategies are built in one loop), :732-734 (`_error = ex.Message`); Domain/Simulation/TradingStrategies.cs:37-45 and :80-88; Domain/Simulation/TradeSimulator.cs:28-36. Issue: number fields have only min and max attributes, so a fast period at or above the slow period throws an English exception that replaces every row, including buy-and-hold. Suggestion: validate each field inline with a localised message and disable Run; build only the strategies being shown.

- **U-03** (medium) Inverted or out-of-range dates silently give a flat result. Evidence: Domain/Simulation/TradeSimulator.cs:38-42 (no candles returns a result with final value equal to the investment and no error); Simulator.razor:278-287 and :617-627 (From and To fields); :636-637 (a partially typed date parses to null and clears the bound silently). Suggestion: reject From later than To and dates outside the data range with a visible message; keep the last valid value.

- **U-04** (low) The "Auto" button label is unclear, its explanation is a tooltip only, and there is no way to restore the stored optimal values after editing. Evidence: Simulator.razor:110-112 (text "Auto", `title` attribute only), :36 and :595-607 (optimal values applied only on coin change). Suggestion: rename to "Optimise parameters" with visible help text, and add a "Restore optimal values" button.

- **U-05** (medium) On the live page, a coin the feed does not list shows "connecting" and "Waiting for the first tick" with no timeout. Evidence: Presentation/Pages/LivePrices.razor:488-490 (status "Waiting for ticks", connecting style), :263-266 (the explanation appears only in the side panel, and only while no tick has arrived), Infrastructure/Prices/WebSockets/WebSocketRealtimeFeed.cs:43-76 (silent reconnects). Issue: a visitor cannot tell "not listed on this exchange" from "still connecting". Suggestion: after about 15 seconds without a tick, show "No tick from {source} for this coin" with a control to switch the source.

- **U-06** (medium) Dropped connections are not shown as reconnecting, and "connection failed" has no retry. Evidence: Application/Prices/LivePriceService.cs:151-176 (state is Live on a tick and Failed only on an exception); WebSocketRealtimeFeed.cs:43-76 (reconnects with backoff and reports nothing); LivePrices.razor:246-257 (source list), :473-476 (failed status). Issue: a dropped socket keeps the source at "live" until the 30-second stale threshold; the failed state is almost unreachable because the feed never ends with an exception. Suggestion: have the feed report a Reconnecting state through LivePriceService, and add a Reconnect button.

- **U-07** (medium) The first visit is always in English; the browser language is ignored. Evidence: Program.cs:41-45 (applies the stored language or English); Presentation/Services/LanguageStore.cs:13-25 (returns the default when nothing is stored); Presentation/Components/LanguageSelector.razor:23-27 (starts from the UI culture, which is English at that point). Suggestion: when nothing is stored, use the browser language if it is supported, keeping any stored choice first.

- **U-08** (medium) The money supply page is entirely English while the rest of the site is translated. Evidence: Presentation/Pages/MoneySupply.razor:15-28 (title, eyebrow, heading, lead, empty state), :36-52 (stat labels), :87 (aria-label "Chart range"), :96 (hint), :127 (series name "M2 money stock"), :162-163 (footnote). Compare NationalDebt.razor, which uses T(). Suggestion: wrap these strings in T() or F() and add keys to Presentation/Resources/Strings.*.resx; add a test that flags plain English text in pages.

- **U-09** (low) Numbers and currency use English conventions in every language. Evidence: Application/Formatting/PriceFormatting.cs:8-18 (invariant culture); Presentation/Localization/Languages.cs:28-32 (the decision is documented for developers); Pages/Home.razor:92 (literal "$" prefix). Issue: visitors in German, French, Hungarian, Italian or Spanish see 1,234.56 and "$" throughout, without a note. Suggestion: keep invariant parsing, but format the display in the UI culture and state the choice in Settings.

- **U-10** (low) English literals appear in shared formatting and on the live page. Evidence: Application/Formatting/PriceFormatting.cs:15 ("n/a" returned by Percent); Presentation/Pages/LivePrices.razor:528-529 (PercentText returns a literal "n/a"). Suggestion: have presentation pass a localised "n/a" into the formatters, or return null and let the page decide.

- **U-11** (low) A language change reloads the whole application. Evidence: Presentation/Components/LanguageSelector.razor:41-47 (`forceLoad: true`). Issue: this resets simulator inputs, stops live streams and reloads the WebAssembly runtime. Suggestion: apply the new culture in place and re-render; if that is too costly, say so in the selector's help text.

- **U-12** (medium) The assistant gives no progress indication, no way to stop, and no way to clear the conversation. Evidence: Presentation/Components/AssistantChat.razor:70 (AskAsync called with no progress callback and no cancellation token); Application/Assistant/AssistantService.cs:32-35 and :52 (the onToolCalled callback exists and is not used). Suggestion: pass the callback to show "Looking up BTC...", add a Clear button, and pass a cancellation token from a Stop button.

- **U-13** (low) The assistant sits below the table and the signal list on the home page, so it is easy to miss. Evidence: Presentation/Pages/Home.razor:170. Suggestion: add an anchor link in the page header, or move the chat to a dedicated page.

- **U-14** (low) The export buttons are disabled with no explanation. Evidence: Presentation/Pages/PriceHistoryPage.razor:92-93. Suggestion: show a hint or a tooltip with the reason, such as "no candles for this source".

- **U-15** (low) Coin pages remain reachable for coins the user has deselected, which conflicts with the Settings text. Evidence: Presentation/Pages/CoinDetail.razor:206 (CoinsFrom without DisplayedCoins); Settings.razor:45 (says the pages list only the selected coins). Suggestion: apply the selection on the coin page too, or reword the Settings text to say "list".

- **U-16** (low) The home page repeats the same explanation twice and adds a note to every row. Evidence: Home.razor:61-63 and :137-139 (same explanation), :106 and :120 (per-row note). Suggestion: keep one explanation next to the table and use a tooltip or info panel.

- **U-17** (medium) Columns are hidden at smaller widths with no way to reach them. Evidence: Home.razor:74-77 (30-day change, day high, day low and volume are hidden below large breakpoints); CoinDetail.razor:127 (volume); ForecastPage.razor:150-151 (low and high are hidden below medium). Suggestion: add a details row or expander per row that shows the hidden values, or reorder columns by priority.

- **U-18** (low) The "24h" and "7d" changes are one and seven daily candles back, not rolling windows, and the page does not say so. Evidence: Domain/Prices/CoinPrice.cs:15-24 (ChangePercent(daysBack) compares with the candle that many rows back); Home.razor:72-73; MarketCap.razor:131; compare LivePrices.razor:87 ("Change, 24 h", rolling). Suggestion: rename the columns "1 day" and "7 days" or add a tooltip that says "daily candles".

- **U-19** (low) "Use the range buttons to reset" may not reset the zoom when the active range is clicked again. Evidence: Presentation/Pages/MarketCap.razor:88, :92 (`@key="_selectedRange.Label"`), :221 (SelectRange applies the same range); also MoneySupply.razor:96, NationalDebt.razor:69 and :72. Issue: the chart is only rebuilt when the key changes. Suggestion: add a visible "Reset zoom" button that changes the key, as the live page already does (needs verification in the browser).

- **U-20** (low) Mouse-wheel zoom probably takes over page scrolling. Evidence: Presentation/Pages/CoinDetail.razor:94-96 (EnableMouseWheelZooming). Suggestion: turn off wheel zoom, or require a modifier key (needs verification in the browser).

- **U-21** (medium) On narrow screens the navigation scrolls sideways with a hidden scrollbar, so later items can be missed. Evidence: Presentation/Layout/MainLayout.razor:14-26 (eleven links); wwwroot/css/app.css:211-219 (`.site-nav` with `overflow-x: auto` and `scrollbar-width: none`). Suggestion: group the links, or use a menu button below a breakpoint (needs verification at phone width).

- **U-22** (low) If the national debt data is missing, the whole national debt page shows only a warning, including the M2 and coin-price chart that does not need the debt series. Evidence: Presentation/Pages/NationalDebt.razor:26-29 (warning replaces everything), :99-174 (the money chart sits in the else branch). Suggestion: render each section independently.

- **U-23** (low) Polish items. The footer year is fixed at 2026 and the footer text is English (Presentation/Layout/MainLayout.razor:39). The AI model page title omits the version (Pages/AiModel.razor:9). Range labels "1M", "3M", "All" are not translated (Pages/CoinDetail.razor:158-168, MarketCap.razor:181-186).

### Accessibility

- **A-01** (medium) Charts have no text alternative, and several charts have no equivalent table. Evidence: Pages/CoinDetail.razor:85-110; NationalDebt.razor:71-95 and :128-172 (no table on the page); MoneySupply.razor:102-157 (no table); MarketCap.razor:91-115 (no series table); Simulator.razor:293-351 (no equity table). Suggestion: add a visible sentence summarising the chart (latest value, range, change) and an accessible data table toggle; check whether the Syncfusion version exposes a chart description (needs verification).

- **A-02** (medium) Chart zoom and pan are mouse-only. Evidence: CoinDetail.razor:94-96; LivePrices.razor:181-183; MarketCap.razor:101-103; NationalDebt.razor:81-83; MoneySupply.razor:122-124. The hint text says "drag or scroll". Suggestion: make the range buttons the primary keyboard control and document keyboard zoom if the chart supports it.

- **A-03** (medium) Scrollable regions may not be reachable by keyboard. Evidence: wwwroot/css/app.css:1410-1413 (`.history-grid` with `overflow: auto`) and PriceHistoryPage.razor:117-118 (no tabindex); Simulator.razor:362 (inline `max-height` with overflow). Suggestion: add tabindex="0" and a label to each scroll container, or remove the inner scroll (needs verification in Chromium).

- **A-04** (medium) Essential explanations are only in `title` tooltips, which keyboard and touch users cannot reach. Evidence: Pages/Home.razor:78-79 (headers "Next buy" and "Next sell"), :103 and :117 (cell titles); Simulator.razor:111 (Auto); MarketCap.razor:57 (share bar, which is aria-hidden at :53). Suggestion: show the explanation as visible text or an expandable "What is this?" element.

- **A-05** (medium) Warning text uses Bootstrap's default yellow, which is probably below contrast requirements on the page background. Evidence: Presentation/Components/DataSourceCredit.razor:9 and LanguageSelector.razor:18 (`text-warning`); app.css does not override it. Suggestion: use a darker warning text colour or body text with an icon; measure with a contrast checker (needs measurement).

- **A-06** (low) Error alerts lack role="alert". Evidence: Simulator.razor:132-135; Pages/AiModel.razor:71 and :76 (no role; compare PriceHistoryPage.razor:99, which has one). Suggestion: add role="alert" to error alerts.

- **A-07** (low) Some tables have no caption and header cells have no scope. Evidence: Pages/LivePrices.razor:208-215; Simulator.razor:147-155 and :363-372. Suggestion: add visually hidden captions and scope="col".

- **A-08** (low) Several signals rely on colour: candle colours (CoinDetail.razor:107-108), the live trend palette (LivePrices.razor:276-279) and the market share palette, where red and green sit next to each other (MarketCap.razor:192-196). Suggestion: add a pattern, a sign or a label; choose a palette that separates for colour-blind users.

- **A-09** (low) The host page's loading indicator and error panel are not accessible. Evidence: wwwroot/index.html:24-30 (loading graphic with no text or role); :32-36 (dismiss control is a glyph in a span with no name; English-only text). Suggestion: add role="status" with localised text, and make the dismiss control a button with an accessible name.

- **A-10** (low) Links that open in a new tab give no indication. Evidence: Pages/Settings.razor:110, :135, :160, :185; LivePrices.razor:251; Pages/Disclaimer.razor:37-38. Suggestion: add visually hidden "(opens in a new tab)" text.

- **A-11** (low) The Settings tabs have the tab roles but no arrow-key navigation. Evidence: Pages/Settings.razor:18-33 (buttons with click handlers only). Suggestion: implement the ARIA tab pattern with roving tabindex and arrow keys, or use a segmented button group.

### Functionality (missing or possible features)

- **F-01** (medium) The price history page cannot switch between daily sources, because its Source list contains only the source selected in Settings. Evidence: Presentation/Pages/PriceHistoryPage.razor:76-81 (the list), :171 (`HistorySources` returns at most one source), :197 (a comment says live feeds are listed, which is not true); Application/Prices/DataSourceSelection.cs:13-15. Suggestion: list all three daily histories on the page and show the difference between sources for a chosen day.

- **F-02** (medium) The forecast page gives no evidence of how accurate the model has been. Evidence: Presentation/Pages/ForecastPage.razor:55-98 (forecast and band only); Infrastructure/Forecasting/MlNetPriceForecaster.cs (no evaluation output). Suggestion: show a backtest of the last 30 to 90 days (mean absolute error and share of closes inside the band) next to the forecast.

- **F-03** (medium) Simulated trades cannot be exported, and the trades table has no fee column. Evidence: Pages/Simulator.razor:355-389. Suggestion: add a CSV export of the trades, with a fee column, reusing the CSV approach of the price history page.

- **F-04** (low) The simulator reports few metrics and one benchmark. Evidence: Simulator.razor:179-210 (four stat cards); :191 (buy and hold is the only benchmark). Suggestion: add time in market, annualised return and the benchmark for each strategy.

- **F-05** (medium) There is no data-freshness warning. Evidence: Pages/Home.razor:199-201 and PriceHistoryPage.razor:174-176 (show the update time only); NationalDebt.razor:223-225. Suggestion: show a banner when the newest candle or updated.txt is older than an agreed number of days, with localised text.

- **F-06** (low) There are no alerts, watchlists, or copy-to-clipboard for the trigger levels. Evidence: Pages/Home.razor:61-63 and :137-139 (the explanations describe the triggers, but nothing can be copied or saved). Suggestion: add a copy button per trigger; consider price alerts later, as a separate feature.

- **F-07** (low) The app is not installable and does not work offline. Evidence: wwwroot has no manifest file; wwwroot/index.html:9-13 (no manifest link, no service worker). Suggestion: add a web app manifest; add a service worker later if offline use matters.

- **F-08** (low) The price history table has no date filter and no search. Evidence: Pages/PriceHistoryPage.razor:131-140 (virtualised rows, order control only). Suggestion: add from and to dates, reusing the simulator's date input pattern.

- **F-09** (low) Only one realtime exchange can be active, so the exchanges cannot be compared. Evidence: Pages/Settings.razor:118-141 (radio group); Application/Prices/DataSourceSelection.cs:18-19. Suggestion: allow a comparison view for two or more sources, as a later feature.

- **F-10** (low) The money supply and national debt source selectors each offer only one option. Evidence: Pages/Settings.razor:143-191; Domain/Economy/EconomicSources.cs:12-25 (one source each). Issue: a choice with one option implies alternatives that do not exist. Suggestion: show the source as a fixed credit, or add a second source.

- **F-11** (medium) The assistant answers only in English, and the interface does not say so. Evidence: wwwroot/js/gemini-nano.js:8-12 (expected input and output languages are English only); Presentation/Components/AssistantChat.razor:34-36 (no language note); Presentation/Localization/Languages.cs:13-21 (six interface languages). Suggestion: state "answers in English" in the chat panel; localise the prompt later if needed.

- **F-12** (low) The live chart history starts again on every visit. Evidence: Application/Prices/LivePriceService.cs:62-63 and :107-112 (history is dropped when streams stop); LivePrices.razor:545-551 (Stop on leaving). Suggestion: keep a session-level history per symbol.

### Architecture and code design

- **C-01** (medium) The simulator page holds the whole workflow in one 824-line file: state, strategy construction, optimiser orchestration, URL sync and formatting. Evidence: Presentation/Pages/Simulator.razor:394-823. Suggestion: move the run and optimise logic into a view model or service with unit tests, and keep the markup in components.

- **C-02** (medium) The coin list is written in six places, so adding a coin means editing all of them. Evidence: Infrastructure/Prices/EmbeddedPriceHistory.cs:15-23; CryptoUpdater/Program.cs:55; Application/Prices/DisplayedCoins.cs:12; Application/Prices/CirculatingSupply.cs:13-21; Domain/Simulation/OptimalDefaults.cs:20-28; .github/workflows/ci.yml:53. Suggestion: define one coin catalogue (a JSON file read by the updater and the app, or a Domain type) and add a test that the lists agree.

- **C-03** (medium) Range definitions and windowing logic are repeated across five pages. Evidence: CoinDetail.razor:158-168 and :255-280; MarketCap.razor:177-187 and :224-238; MoneySupply.razor:183-192 and :248-273; NationalDebt.razor:189-197, :230-239 and :308-322; Simulator.razor:402-412. Suggestion: one shared chart-range type and window helper, with tests.

- **C-04** (medium) The trigger calculation re-implements the RSI decision rule separately from the strategy, so the two can disagree. Evidence: Domain/Simulation/TradingSignals.cs:84-107 and :121-127 versus TradingStrategies.cs:103-127. Suggestion: expose the decision step from the RSI strategy and reuse it for triggers, including the holding state (see D-07).

- **C-05** (medium) There is no error boundary and no logging in any layer. Evidence: wwwroot/index.html:32-36 (generic unhandled-error panel); a search of the source found no ErrorBoundary, ILogger or LogError; Infrastructure/Prices/PriceHistoryCsv.cs:10-20 (a malformed line throws). Suggestion: wrap page bodies in an ErrorBoundary with a localised message, and log through ILogger to the browser console.

- **C-06** (low) The live page derives trend, range, chart and formatting state in its own code block (554 lines). Evidence: Presentation/Pages/LivePrices.razor:351-420 and :427-447. Only the service is unit-tested (Application.Tests/LivePriceServiceTests.cs). Suggestion: move the derived state into a view model with tests.

- **C-07** (low) LivePriceService raises an event inside its lock. Evidence: Application/Prices/LivePriceService.cs:198-217 (Changed is invoked inside the lock at :215); :165 is outside the lock. Suggestion: raise the event after releasing the lock, to avoid re-entrancy surprises.

- **C-08** (low) There are two localisation catalogues with separate coverage: Strings.resx in Presentation and Messages.resx in Application. Evidence: Presentation/Localization/Loc.cs:12-24; Application/Localization/Messages.cs:11-22; the Presentation LocalizationTests check only Strings. Suggestion: add a key-parity test for both catalogues.

- **C-09** (low) The assistant's availability is a string compared with "available". Evidence: Presentation/Components/AssistantChat.razor:11 and :50; Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs:16. Suggestion: use an enum.

- **C-10** (low) The "USDT" naming is used for USD sources. Evidence: Domain/Prices/CoinPrice.cs:10 (CoinSymbol removes "USDT" by string replacement); Infrastructure/Prices/WebSockets/UsdPairs.cs:9-14; Coinbase/CoinbaseTickerParser.cs:33; Kraken/KrakenTickerParser.cs:54. Suggestion: store the quote currency with each source and coin, not in the symbol.

### Data and price history

- **D-01** (high) The newest candle is written while its day is still open, and the site presents it as a final close. Evidence: CryptoUpdater/Program.cs:14-15 (re-runs refresh the latest, still-open day); :97 (today is the end of every fetch); :205 (the fetch restarts from the last stored day); committed data: the newest row in each source is dated 2026-11-29, the day of this review, and updated.txt says 08:39 UTC. Six candles in five of the six Yahoo files fail the OHLC check (close or open outside the low-to-high range), all dated 2026-11-28 or 2026-11-29; the Binance and Coinbase files have none. Pages use this value as "Latest close", "Latest candle", for market cap and for the triggers (Home.razor:92, Market cap page, TradingSignals). Issue: provisional prices appear as settled daily closes. Suggestion: exclude the open day from published candles, or mark the newest candle as provisional in the data and the UI; re-fetch once the day has closed.

- **D-02** (high) The Volume column is labelled USDT, but the sources store different units. Evidence: Pages/Home.razor:77 and :98; CoinDetail.razor:127 and :140; PriceHistoryPage.razor:126 and :137; CryptoUpdater/Program.cs:329-333 (Binance writes kline index 5) and :398-402 (Coinbase writes the base volume); committed data for BTC on 2026-11-29: Yahoo 12,092,883,000, Binance 10,202.3, Coinbase 3,273.3. The magnitudes suggest Yahoo is a USD amount and the others are BTC quantities (needs verification against each provider's documentation). Suggestion: store the unit with each source, label it per source, or show quote volume for all sources.

- **D-03** (high) Yahoo data is hard-wired in several places, so a source chosen in Settings is not used there. Evidence: Presentation/Pages/Simulator.razor:485 (`PriceHistory.Coins`); Settings.razor:242 (coin list from Yahoo) and :95 (text says the simulator follows the chosen daily source); Application/Assistant/PriceHistoryTools.cs:24, :29 and :59; Application/Assistant/AssistantService.cs:90; Infrastructure/Prices/EmbeddedPriceHistory.cs:51 (`Coins` is `CoinsFrom(Yahoo)`); Presentation/Components/AssistantChat.razor:35 (says answers come from "the daily price history on this page"). Issue: the simulator and the assistant use Yahoo data whatever the user chose. Suggestion: use `CoinsFrom(settings.DailySource)` in the simulator and the assistant, and pass the source to the tools; update the Settings text if the decision is intended.

- **D-04** (high) The simulator trims the candles before its strategies run, so indicators have no warm-up, which contradicts the simulator's documentation (needs verification by running the page). Evidence: Domain/Simulation/TradeSimulator.cs:14 (documents that indicators use the full history); Presentation/Pages/Simulator.razor:708-715 (candles are filtered by PeriodCandles first, then passed to TradeSimulator.Run); Domain/Simulation/TradingStrategies.cs:57-68 and :103-127 (values without enough history count as not invested). Issue: for a window shorter than the slow average, the SMA strategy sells on the second day and cannot buy again inside the window; the RSI strategy is similarly affected for short windows. Suggestion: compute the strategies on the full history and trim only the reported equity and trades; add a test for a short window.

- **D-05** (high) The market cap history applies today's circulating supply to every past day. Evidence: Application/Prices/MarketCapitalization.cs:75-79 (fixed supply per coin across all dates); Presentation/Pages/MarketCap.razor:52-53 and :90 ("total market capitalization over time"). Issue: historical totals are computed with a supply figure from today, which is materially wrong for coins whose supply grew (for example DOGE and XRP). Suggestion: label the chart as "today's supply applied to past closes", or use a supply history per coin if one can be sourced.

- **D-06** (high) The "optimal" parameters are fitted in-sample to the full history and shown on the home page as optimal, without that caveat. Evidence: Domain/Simulation/OptimalDefaults.cs:6-16 (says they were fitted to the full history and do not predict the future); Presentation/Pages/Home.razor:62 ("stored optimal parameters") and :143 ("optimal parameters stored for each coin"). The simulator does add the caveat (Simulator.razor:173). Suggestion: rename the home page wording to "fitted parameters" and add the in-sample caveat next to the trigger table.

- **D-07** (medium) The "next buy" and "next sell" triggers ignore whether the strategy already holds the coin, while their tooltip says they are changes of decision (needs verification by running a scenario). Evidence: Domain/Simulation/TradingSignals.cs:93-107 (the levels depend only on the RSI thresholds); Home.razor:78-79 and :103, :117 (tooltips say "would change its decision"). The existing tests (TradingSignalsTests) cover only RSI already past a threshold, not the holding state. Suggestion: take the holding state from the latest decision, and return no level when the change would not change the decision.

- **D-08** (medium) Circulating supply is hand-maintained, with no as-of date and no source. Evidence: Application/Prices/CirculatingSupply.cs:3-10 (approximate, hand-maintained, no date); Presentation/Pages/MarketCap.razor:164-166 (describes the figures as approximate values kept in the app). Suggestion: add an as-of date and a source note per figure, and a reminder or test that flags figures older than a set period.

- **D-09** (medium) The stored optimal parameters are static constants, dated 2026-11-28, and no test regenerates or checks them against the data. Evidence: Domain/Simulation/OptimalDefaults.cs:12-16 (last update stated, recalculation required by hand); the data now ends 2026-11-29; Domain.Tests OptimalDefaultsTests and Infrastructure.Tests OptimalDefaultsCoverageTests check only shape and search-space bounds. Suggestion: add a script that regenerates the parameters from the data and a test that flags a mismatch; document the procedure in the README.

- **D-10** (medium) updated.txt records the last run that changed data, but the history page says the prices were "last downloaded". Evidence: CryptoUpdater/Program.cs:99-100 and :167-171 (written only when a value changed); Presentation/Pages/PriceHistoryPage.razor:35-37 ("When the prices were last downloaded"); Infrastructure/Prices/EmbeddedPriceHistory.cs:58-68. Suggestion: show both times, "last checked" and "last changed", or correct the label.

- **D-11** (medium) The national debt page's "Latest data" shows the time of the price update, not the date of the debt series. Evidence: Presentation/Pages/NationalDebt.razor:49-50 and :223-225 (uses PriceHistory.LastUpdatedUtc); committed USDDebt data ends with 2026-04-01. Suggestion: show the series' own latest quarter and its publication date.

- **D-12** (medium) The market cap history is limited to the days on which every selected coin has a candle, so the shortest series sets the start. Evidence: Application/Prices/MarketCapitalization.cs:81-83 (intersection of days); committed Coinbase files have 1,921 to 2,525 rows per coin, against 2,525 for BTC. Suggestion: show the start date of the total, or compute the total over the days where at least one coin has data and label the partial coverage.

- **D-13** (medium) One failed fetch makes the updater exit with an error, and the workflow then skips the commit and pull request steps, even though other files were fetched. Evidence: CryptoUpdater/Program.cs:173 (exit code 1 when any failure is counted); .github/workflows/update-prices.yml:37-38 (no continue-on-error) and :40-51 (the PR and commit steps run only after success). Suggestion: commit the files that succeeded and report the failures separately, or make the failure visible without discarding successful updates.

- **D-14** (high) Data reaches the main branch automatically with no content check. Evidence: .github/workflows/update-prices.yml:47-75 (commits and auto-merges every change); CryptoUpdater/Program.cs:260-264 (the only check is for an empty FRED download); the six OHLC violations in D-01 are already in the committed files. Suggestion: add a validation step before the pull request: OHLC order, date order, no duplicate dates, minimum row counts, and a maximum single-day move that opens a review instead of auto-merging.

- **D-15** (medium) The hourly schedule combined with the open-day refresh may create a pull request, a merge and a redeploy every hour (needs verification from the Actions history). Evidence: .github/workflows/update-prices.yml:4-6 (hourly schedule), :40-75 (commit, PR, auto-merge and deploy); CryptoUpdater/Program.cs:14-15 (the open day is refreshed on each run). The local history shows five commits titled "Update price history". Suggestion: refresh the open day only once a day, and skip the commit when only the open day changed.

- **D-16** (low) A single malformed line makes the whole source fail, not just that coin. Evidence: Infrastructure/Prices/PriceHistoryCsv.cs:10-20 and :23-37 (no per-line handling); EmbeddedPriceHistory.cs:70-88 (one exception in the Lazy loader breaks the source). Suggestion: skip and count bad lines, and show a data warning.

- **D-17** (low) Re-fetched days overwrite stored rows silently, and the log records only counts. Evidence: CryptoUpdater/Program.cs:205-216 (rows replaced by key), :230 (only counts printed). Suggestion: log changed values, or keep a short revision record for each date.

- **D-18** (low) The Yahoo price conversion through a 32-bit float may not recover the intended decimals (needs verification). Evidence: CryptoUpdater/Program.cs:484-492 (the comment says the shortest round-trip string recovers the intended value). Suggestion: parse the Yahoo JSON values with the decimal type, or test the conversion against known values.

### Performance

- **P-01** (medium) The auto-optimiser runs 4,026 full simulations (2,605 SMA plus 1,421 RSI combinations, counted from the constants in the code) on the browser's only thread, with no cancel (needs measurement). Evidence: Domain/Simulation/StrategyOptimizer.cs:22-25 (yields every 100 evaluations), :28-59 (grid), :86-98 (loop); Simulator.razor:110-112 and :742-815. Suggestion: move the search to a Web Worker or make it cancellable; reduce the grid or evaluate on a coarser step first.

- **P-02** (medium) The forecast trains synchronously on the UI thread whenever the coin or horizon changes, with no busy state after the first render (needs measurement). Evidence: Presentation/Pages/ForecastPage.razor:34-45 (`@bind:after="Recalculate"`), :199-224 (training on first render only; Recalculate is synchronous); Infrastructure/Forecasting/MlNetPriceForecaster.cs:146-160. Suggestion: run the training off the render path with a busy indicator, or cache the model per coin and horizon.

- **P-03** (medium) The live page rebuilds its chart and table on every tick and once a second (needs measurement at high tick rates). Evidence: Application/Prices/LivePriceService.cs:155-165 (Changed raised per tick); Presentation/Pages/LivePrices.razor:351-383 and :427-447 (rebuild of the 300-point series, the minimum and maximum, and the 50 rows), :449-453 (per tick), :455-468 (per second). Suggestion: coalesce updates to a few per second and keep the clock separate from the data.

- **P-04** (medium) The ML.NET, Syncfusion and all price data sit in one WebAssembly download, and no lazy loading is configured (needs measurement of the payload). Evidence: CryptoDashboard.Infrastructure.csproj (Microsoft.ML reference and embedded data files); CryptoDashboard.csproj:7 (no lazy-loading setting). Suggestion: measure the download size, then lazy-load the forecast assembly on the forecast page.

- **P-05** (low) Charts are recreated on every range or run change, which resets the zoom and re-renders the whole chart. Evidence: CoinDetail.razor:85; MarketCap.razor:92; Simulator.razor:293 (`@key="_runId"`). Suggestion: update the data series in place where Syncfusion allows it.

### Security and privacy

- **S-01** (medium, latent) The settings model can carry a bearer token that the browser sends to the model endpoint, and the configuration file is public. Evidence: Configuration/GeminiNanoConfiguration.cs:21 (reads ApiKey); Infrastructure/Assistant/GeminiNanoSettings.cs:29-33 (documents that the value is public); Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs:34-37 (sends it). The shipped appsettings.json does not set it. Suggestion: remove ApiKey from the browser build; use a server-side proxy if an authenticated endpoint is ever needed.

- **S-02** (medium) Google Tag Manager loads on every page with no notice and no consent step, and the Disclaimer and Settings pages do not mention analytics. Evidence: wwwroot/index.html:15-20 (external script and dataLayer setup); Pages/Disclaimer.razor:15-41 (no mention); Pages/Settings.razor:15 (says settings are saved in this browser only); README.md (Analytics section). Suggestion: add a consent banner or remove the tag; state what is measured in the disclaimer.

- **S-03** (medium) The Syncfusion licence key is written into the published, publicly served appsettings.json (needs verification of the licence terms). Evidence: .github/workflows/deploy.yml:31-39 and ci.yml:23-31 (the key is written into wwwroot/appsettings.json, which is copied into the site). The key value is not reproduced here. Suggestion: check the licence terms; if the key must not be public, move it to a build-time define or accept the exposure and document it in the README.

- **S-04** (medium) The price update job has write permissions, creates and auto-merges a pull request, and triggers the deploy workflow. Evidence: .github/workflows/update-prices.yml:14-17 (contents, pull-requests and actions write), :60-75 (PR creation, auto-merge and workflow dispatch). Suggestion: split the job so that the bot only creates a pull request; require checks and an approval, or use a GitHub App token with narrower scope.

- **S-05** (medium, needs verification) The embedded data comes from third-party providers (Yahoo Finance, Binance, Coinbase, FRED) and is redistributed in a public repository and site. Evidence: Infrastructure/Prices/EmbeddedPriceHistory.cs:9-12 (describes the sources); Pages/Disclaimer.razor:24 (says use is subject to the source's terms, without listing them). Suggestion: review each provider's terms for redistribution, and list them on the disclaimer page.

- **S-06** (low) Raw exception text is shown to visitors. Evidence: Components/AssistantChat.razor:80 (`exception.Message`); Pages/AiModel.razor:92 and :194; PriceHistoryPage.razor:236; Simulator.razor:734. Suggestion: show a localised generic message and log the detail to the console.

- **S-07** (low) The configured model endpoint is shown on the page, and any credentials in its URL would be shown too. Evidence: Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs:11 (Description includes the endpoint); Components/AssistantChat.razor:31; Pages/AiModel.razor:25. Suggestion: show the host name only.

- **S-08** (low) There is no content security policy and no integrity attribute on the external script. Evidence: wwwroot/index.html:15 (external script with no integrity); no CSP meta tag. Suggestion: add a restrictive CSP meta tag (GitHub Pages cannot set headers) and test the app under it.

- **S-09** (low) Actions are pinned to major version tags, not to commit SHAs. Evidence: .github/workflows/ci.yml:16 and :19; deploy.yml:24; update-prices.yml:27. Suggestion: pin to full commit SHAs and let Dependabot update them.

- **S-10** (low, needs verification) The auto-merge fallback could merge directly without waiting for required checks, depending on branch protection. Evidence: .github/workflows/update-prices.yml:66-69 (`gh pr merge --auto ... || gh pr merge ...`). Suggestion: remove the fallback and require the auto-merge to succeed; check the branch protection settings.

- **S-11** (low) Live price connections run from the visitor's browser directly to the exchanges, and the disclaimer does not say so. Evidence: Infrastructure/Prices/Binance/BinanceRealtimeFeed.cs:9; Coinbase/CoinbaseRealtimeFeed.cs:13; Pages/Disclaimer.razor (no mention). Suggestion: add a privacy note on the live page or the disclaimer.

- **S-12** (low) There is no single control to clear all stored data. Evidence: Presentation/Services/SettingsStore.cs:14 (one localStorage key for settings) and LanguageStore.cs:11; Pages/Settings.razor has only per-tab resets. Suggestion: add a "Clear saved data" control that removes both keys.

### Testing and CI

- **T-01** (medium) The deploy workflow does not wait for the test workflow. Evidence: .github/workflows/deploy.yml:3-6 (runs on push to main); ci.yml:3-7 (separate workflow on the same push). Suggestion: make the deploy depend on a successful CI run (workflow_run gate or a shared job), or enforce required checks on main (needs verification of branch protection).

- **T-02** (medium) The browser scenarios cover nine features and seventeen scenarios, and leave out most of the newer pages. Evidence: CryptoDashboard.Scenarios.Tests/Features/*.feature (AiModelStatus, CoinPriceHistory, Dashboard, Disclaimer, NationalDebt, Navigation, PriceForecast, PriceHistory, TradeSimulator). Not covered: the live prices page, the settings page, the market cap page, the money supply page, the language switch, the assistant chat, the exports, and the optimiser. Suggestion: add scenarios for each, starting with settings and live prices.

- **T-03** (medium) No accessibility check runs automatically. Evidence: CryptoDashboard.Scenarios.Tests package references (Reqnroll, Playwright, MSTest, Microsoft.AspNetCore.Mvc.Testing); no accessibility assertions were found. Suggestion: add an axe-based scan of each page in the Playwright suite, starting with error-free and no serious violations.

- **T-04** (medium, needs verification) The browser scenarios set no viewport, so no mobile or tablet layout is tested. Evidence: CryptoDashboard.Scenarios.Tests/Support (no viewport setting found). Suggestion: run the navigation and home scenarios at a phone width as well.

- **T-05** (medium) The updater has no tests and no test project. Evidence: CryptoUpdater/Program.cs (492 lines, top-level statements, no test project in CryptoDashboard.slnx). The Yahoo, Binance, Coinbase and FRED parsers and the failure behaviour are untested. Suggestion: move the parsers into a library and add a test project with recorded responses.

- **T-06** (medium) No test checks the invariants of the embedded data, and the CI gate checks only file names. Evidence: .github/workflows/ci.yml:50-58 (grep for six names; the names also match the subfolder files, and the FRED and updated.txt files are not checked). Suggestion: add tests for OHLC order, date order, duplicates and minimum rows per file, and make the CI gate check the full list of expected resources.

- **T-07** (medium) The trigger path with a holding strategy and the windowed simulator path have no tests. Evidence: Domain.Tests/TradingSignalsTests.cs:82-100 (RSI already past a threshold only); Presentation/Pages/Simulator.razor:708-715 (windowing path, no test found). Suggestion: add tests for both (needs verification against TradeSimulatorTests content).

- **T-08** (medium) The Presentation tests cover helper classes only, and there are no page-level component tests. Evidence: CryptoDashboard.Presentation.Tests (MSTest and Configuration packages only; tests named LocalizationTests, SimulatorLinkTests and PresentationTests); no bUnit reference. Suggestion: add bUnit tests for the pages with logic (simulator, live prices, price history, settings).

- **T-09** (low) SettingsStore and LanguageStore have no tests. Evidence: Presentation/Services/SettingsStore.cs and LanguageStore.cs; no test project references them. Suggestion: test load, save, invalid JSON and storage failure using a fake IJSRuntime.

- **T-10** (low) A stale generated file has no source feature. Evidence: CryptoDashboard.Scenarios.Tests/Features/GeminiNanoStatus.feature.cs (ignored by .gitignore:9, its .feature source is gone). Suggestion: delete the file from the working tree.

- **T-11** (low) CI reports no coverage and runs no analysers beyond the compiler's warnings-as-errors. Evidence: .github/workflows/ci.yml:36-45. Suggestion: add coverage reporting and an analyser step.

### Documentation

- **G-01** (high) The forecast page says the model uses ML.NET singular spectrum analysis (SSA). The code and the README say it is a linear SDCA regression. Evidence: Presentation/Pages/ForecastPage.razor:20; Infrastructure/Forecasting/MlNetPriceForecaster.cs:15-18 and :26-27 (SDCA regression; SSA cannot run in WebAssembly); README.md "Price forecast" section. Suggestion: correct the page text to "a linear regression (ML.NET SDCA) on past log returns".

- **G-02** (medium) The forecast band is called a "95% confidence range", but it is a scaled volatility band that is not learned or calibrated. Evidence: ForecastPage.razor:20, :89 and :94 ("95% range", "confidence range"); MlNetPriceForecaster.cs:21-24 (the band is not learned; it is recent volatility scaled by the square root of the horizon). Suggestion: call it a "volatility band" and explain how it is derived.

- **G-03** (medium) The README describes the price update as a manual step, but a workflow runs it hourly and merges automatically. Evidence: README.md "Updating the prices" (run, then commit, then push); .github/workflows/update-prices.yml:4-6 and :40-75. Suggestion: document the automation, its failure modes and how to run it by hand.

- **G-04** (low) The README says a re-run "only fetches new days", but the updater also refreshes the last stored day and the open day. Evidence: README.md "Architecture" section; CryptoUpdater/Program.cs:14-15 and :205. Suggestion: reword to match the behaviour.

- **G-05** (medium) The home page and the disclaimer do not say that the optimal parameters were fitted to the same history. Evidence: Pages/Home.razor:62 and :143; Pages/Disclaimer.razor:15-41 (no mention). The simulator does say it (Simulator.razor:173). Suggestion: add the same caveat to the home page and the disclaimer.

- **G-06** (medium) The assistant's text overstates what the model does. Evidence: Presentation/Components/AssistantChat.razor:35 ("so it quotes the data rather than recalling prices"). The code only instructs the model to use the tools (Application/Assistant/AssistantService.cs:84-86). Suggestion: say the model is instructed to use the price tools and that its answers should be checked against the tables.

- **G-07** (low) The disclaimer covers only daily prices. It does not cover the economic series, the circulating supply figures, the forecast or the assistant. Evidence: Pages/Disclaimer.razor:22-25. Suggestion: add short sections for each data area.

- **G-08** (low) Some code comments no longer match the code. Evidence: Pages/PriceHistoryPage.razor:197 (says live feeds are listed; they are not); Application/Prices/DataSourceSelection.cs:6-9 and :13-15. Suggestion: correct the comments.

- **G-09** (low) The prerequisites for the browser tests are not documented. Evidence: README.md:33-36 (only the dotnet test command); ci.yml:41-42 (Chromium installation). Suggestion: document the Playwright install step and the expected runtime.

- **G-10** (low) The review file currently at Documentation/reviews/design-review.md contains claims the code does not support. Its section C-03 says the live price stack is unused, but Presentation/Pages/LivePrices.razor:313-319 and :335 use LivePriceService. Its D-03 says one failing coin blocks every coin, but CryptoUpdater/Program.cs:103-112 catches failures per symbol (only the final exit code is affected). Suggestion: replace the file with this review, dated, and keep older reviews as history.

## Prioritised next steps

1. D-01: stop publishing the open day as a final close, or mark it provisional in the data and the UI.
2. D-14: add a content validation gate (OHLC, order, duplicates, row minimums, large moves) before the price pull request can merge.
3. D-03: use the chosen daily source in the simulator, the assistant and the Settings coin list, or change the Settings text.
4. D-04: compute the strategies on the full history and trim only the reported output; verify the current effect by running a one-month SMA simulation first.
5. D-02: fix the Volume unit labels per source, after checking each provider's documentation.
6. G-01: correct the forecast page's description of the method (SSA to SDCA regression).
7. D-06: add the in-sample caveat to the home page's "optimal" wording, and to the disclaimer (G-05).
8. D-05: label the historical market cap as "today's supply applied to past closes", or obtain supply history.
9. S-02: add a consent notice or remove the analytics tag; state what is measured.
10. T-01: make the deploy depend on a passing CI run (and check branch protection).