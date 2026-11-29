# CryptoDashboard design review

## Summary

CryptoDashboard is a small Blazor WebAssembly site with a clean layer split. The Domain has no dependencies,
the Presentation project references only the Application, the ports sit in the Application, and the
Infrastructure adapters are wired in one composition root (`CryptoDashboard/Program.cs`). A skip link, labelled tables, `aria-pressed` range buttons, `role="status"` on the Settings page and
reduced-motion rules are in place. The layers are not the main risk. The main risks are in what the site presents as current and
correct, and in how the data reaches production.

The most important findings are: (1) the newest candle is a day that was still open when it was written, and
the site shows it as the latest close, as the "24h" change and as the basis of the trigger levels; (2) the
hourly updater merges its output to `main` without any data check, and the deploy may be dispatched before the
merge completes (needs verification); (3) the "next buy" level is shown for the RSI strategy in its invested state, where a buy
change cannot happen; (4) the Settings page says live prices stream from the selected sources, but no page
consumes the live feed; (5) the forecast page names SSA, while the code trains an SDCA linear regression.

Findings by severity: **high 5, medium 43, low 42 (90 in total)**.

Findings by category: Usability 16, Accessibility 12, Functionality 9, Architecture and code design 10,
Data and price history 12, Performance 4, Security and privacy 9, Testing and CI 10, Documentation 8.

## Method and scope

- **Read in full:** `README.md`; `CryptoDashboard/Program.cs`, `Configuration/GeminiNanoConfiguration.cs`,
  `wwwroot/appsettings.json`, `wwwroot/index.html`, `wwwroot/css/app.css`, `wwwroot/js/gemini-nano.js`,
  `wwwroot/js/download.js`; the pages Home, ForecastPage, Settings, Disclaimer and GeminiNano; the layout
  `Layout/MainLayout.razor`; `Components/AssistantChat.razor`; `Services/SettingsStore.cs`, `PriceStyle.cs`,
  `AppInfo.cs`, `TestIds.cs`; the Domain trade simulator, trading strategies, trading signals, optimal defaults,
  price types and optimizer; `Application/Assistant/AssistantService.cs`, `Application/Prices/DisplayedCoins.cs`,
  `IPriceHistory.cs`, `CirculatingSupply.cs`, `MarketCapitalization.cs`, `Application/Settings/AppSettings.cs`,
  `Application/Formatting/PriceFormatting.cs`; `Infrastructure/Prices/EmbeddedPriceHistory.cs`,
  `PriceHistoryCsv.cs`, `Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs`,
  `Infrastructure/Assistant/BrowserGeminiNano/BrowserGeminiNanoClient.cs`,
  `Infrastructure/Assistant/GeminiNanoSettings.cs` and `Infrastructure/DependencyInjection.cs`;
  `Application/Prices/LivePriceService.cs` (its first 60 lines); `CryptoUpdater/Program.cs` and its project file;
  `CryptoDashboard.Server/Program.cs`; the three workflows, `.github/dependabot.yml`, `CryptoDashboard.slnx` and the
  project files of the host, Presentation and Infrastructure.
- **Read in the parts that carry the cited findings:** `Pages/Simulator.razor` (the code block, the parameter
  markup and the results), `Pages/CoinDetail.razor`, `Pages/MarketCap.razor`, `Pages/PriceHistoryPage.razor`,
  `Pages/AiModel.razor`; the feature files and `CryptoDashboard.Scenarios.Tests/Support/BrowserSession.cs`.
- **Searched (grep) rather than read in full:** `Infrastructure/Forecasting/MlNetPriceForecaster.cs`, the other
  realtime feed and parser classes, the money-supply reader, the export writer, the assistant tools, the Gemini Nano
  prompt translation and model provider, `Presentation/DependencyInjection.cs`, `Charts/*.cs`,
  `Pages/NotFound.razor`, the step definitions and hooks of `CryptoDashboard.Scenarios.Tests/`, and the unit test
  bodies (method names and selected assertions). Findings that rest on a search say so in their evidence.
- **Read-only data checks:** the six candle files and `USDM2.txt.gz` were decompressed in memory with
  `python3 -I`. I checked row counts, date order and uniqueness, OHLC consistency (close and open within the
  low and high), daily moves above 25 percent, the last rows and `updated.txt`. I also replayed the RSI rule of
  `RsiMeanReversionStrategy` in a Python translation to see its holding state on the stored data. This is not the
  app's code and was not run through the app. No file was changed.
- **Read-only git:** `git log` for the data folder, `git ls-files`, `git status`, `git check-ignore`.
- **Counted, not run:** `[TestMethod]` attributes (Domain 44, Application 63, Infrastructure 67, Presentation 12;
  excluding `obj/` and `bin/`); 13 Reqnroll scenarios in the feature files.
- **Not run:** `dotnet build`, `dotnet test`, the browser scenarios, the app in a browser, the updater, the
  workflows and any network request. Not measured: WebAssembly payload size and start-up time, the optimizer's
  run time, forecast training time, colour contrast, screen-reader output, Syncfusion's built-in accessibility
  and the behaviour of Chrome's built-in model. Findings that depend on those are marked `needs verification`.
- **Previous version:** this file already existed in the repository. Its claims were re-checked, not copied.
  Points that did not hold were dropped or corrected: the optimal-defaults comment is accurate for the
  2026-11-28 data it names; `CryptoDashboard.Tests/` holds only ignored `bin/` and `obj/` output; and the forecast
  uses SDCA, not SSA. The earlier version is still in git history (commit 58b5a38).

## Findings

### Usability

- **U-01 (high)**: "Next buy" is shown for the RSI strategy while it is already invested, where a buy change
  cannot happen. **Evidence:** `CryptoDashboard.Presentation/Pages/Home.razor:101-113` (the buy column is shown
  whenever a level exists), `:140-141` (the text says the strategy "stays in its current position until that
  close"); `CryptoDashboard.Domain/Simulation/TradingSignals.cs:84-107` (`NextBuyAndSellForOptimalDefaults` never
  reads the position); `CryptoDashboard.Domain/Simulation/TradingStrategies.cs:111-125` (the `holding` state of the
  RSI rule). **Issue:** the RSI rule is stateful, and a buy level only means something when flat. A Python replay of
  the stored data put all six coins in the invested state. For BTC, ETH, ADA and DOGE the page still shows a buy
  price; for SOL and XRP the buy condition is already met and the cell shows "n/a". Needs verification in the app.
  **Suggestion:** smallest change: show only the level that would change the current decision (sell level while
  invested, buy level while flat) and state the current state per coin ("invested by the RSI rule since <date>").
  Larger change: derive the levels from the strategy's own decision function (see C-04) and add the held-position
  test (T-07).
- **U-02 (high)**: The Settings page says live prices are streamed from the selected sources, but nothing
  consumes the live feed. **Evidence:** `CryptoDashboard.Presentation/Pages/Settings.razor:93-96` ("The live prices
  are streamed from every source you select here, at the same time"); no page reads `LivePriceService` or
  `IRealtimePriceFeed` (searched the Presentation and host code). **Issue:** a visitor can select sources and see
  nothing change, and the copy describes behaviour the app does not have. **Suggestion:** smallest: remove the
  "Data sources" tab until a page uses the feed, or reword the copy to say the selection is stored for a future
  feature. Larger: wire the feed into the Home table with a visible source and a "last tick" time (see C-03).
- **U-03 (medium)**: Simulator results do not follow the inputs; changing the coin, strategy, amount or fee
  leaves the previous result on screen. **Evidence:** `CryptoDashboard.Presentation/Pages/Simulator.razor:37` (coin select, `@bind:after`
  only refreshes the parameters), `:46` (strategy select has no handler), `:54-58` (amount and fee inputs),
  `:114` (the only Run button), `:611-635` (`SelectRange`, the date handlers call `Run()`). **Issue:** the result
  cards, chart and tables can describe a different coin or strategy from the one selected. **Suggestion:** show a
  "settings changed, run again" banner when an input differs from the last run; optionally run on change for the
  cheap cases.
- **U-04 (medium)**: Choosing a coin overwrites the strategy parameters the visitor has typed. **Evidence:**
  `CryptoDashboard.Presentation/Pages/Simulator.razor:37` (`@bind:after="ApplyOptimalDefaults"`), `:597-609` (the five parameter fields are
  replaced unconditionally). **Issue:** no confirmation and no undo. **Suggestion:** smallest: a "Reset to the
  optimal values" button next to the note at `:93-98`; then apply defaults on coin change only when the fields
  still hold the previous coin's defaults.
- **U-05 (medium)**: Input errors appear only after a run, in a banner at the top of the results area, not next
  to the field. **Evidence:** `CryptoDashboard.Presentation/Pages/Simulator.razor:54-88` (inputs with `min` and `max` only), `:133-135`
  (error banner), `:696-724` (`Run` catches only `ArgumentException`); `CryptoDashboard.Domain/Simulation/TradeSimulator.cs:28-36`
  (the investment and fee checks). **Issue:** a visitor who types a value out of range sees no message beside the
  field. **Suggestion:** validate on change and show the message under the field, linked with `aria-describedby`
  and `aria-invalid`.
- **U-06 (medium)**: The forecast trains on the UI thread whenever the coin or horizon changes, with no feedback.
  **Evidence:** `CryptoDashboard.Presentation/Pages/ForecastPage.razor:35` and `:45` (`@bind:after="Recalculate"`), `:202` (`_training` is set only
  in `OnInitializedAsync`), `:217-231` (`Recalculate` calls `Forecaster.Forecast` synchronously);
  `CryptoDashboard.Infrastructure/Forecasting/MlNetPriceForecaster.cs:15-27` (SDCA training in the browser). **Issue:** the page
  freezes without a "Training" message after the first load, and every change retrains from scratch. **Suggestion:**
  set the training flag in the change handler and yield before training; cache the forecast per coin and horizon.
  The run time is not measured (needs verification).
- **U-07 (medium)**: Mouse-wheel zoom on the charts takes over page scrolling. **Evidence:**
  `CryptoDashboard.Presentation/Pages/CoinDetail.razor:95` and `CryptoDashboard.Presentation/Pages/MarketCap.razor:103` (`EnableMouseWheelZooming="true"`); the hint text at
  `CoinDetail.razor:81` and `MarketCap.razor:88` says "Drag or scroll to zoom and pan". **Issue:** a visitor who
  scrolls the page with the pointer over a chart zooms the chart instead. Zoom has no keyboard alternative.
  **Suggestion:** disable wheel zoom (keep selection zoom and the range buttons), or require a modifier key, and
  correct the hint.
- **U-08 (medium)**: The assistant gives no progress indicator, no cancel control and no way to start a new
  conversation. **Evidence:** `CryptoDashboard.Presentation/Components/AssistantChat.razor:58-82` (the call passes only the history, `:71`);
  `CryptoDashboard.Application/Assistant/AssistantService.cs:31-35` (the service accepts `onToolCalled` and a
  `CancellationToken`, neither is used by the UI); `CryptoDashboard.Presentation/Components/AssistantChat.razor:28-42` (no clear action).
  **Issue:** a slow Gemini Nano or HTTP answer shows nothing while tools run, and the history cannot be reset.
  **Suggestion:** pass `onToolCalled` to show "Looking up Bitcoin prices..."; add a Stop button wired to the token
  and a "New conversation" button that clears `_history`.
- **U-09 (low)**: The "no price history" warning can show on the first render, before the saved settings load.
  **Evidence:** `CryptoDashboard.Presentation/Pages/Home.razor:25-28` (warning when `_coins` is empty), `:177` (`_coins` starts empty), `:192-195`
  (loaded in `OnInitializedAsync` after `LoadAsync`); the Settings page avoids this with `_loaded` at
  `CryptoDashboard.Presentation/Pages/Settings.razor:34`. **Issue:** a flash of a false error message. Whether it is visible depends on the
  `localStorage` round trip (needs verification). **Suggestion:** show a loading state until the settings are read,
  as Settings does.
- **U-10 (low)**: The price history page offers a "Source" choice, but the list has one entry. **Evidence:**
  `CryptoDashboard.Presentation/Pages/PriceHistoryPage.razor:77-79` (loop over `PriceSources.All`); `CryptoDashboard.Domain/Prices/PriceSource.cs:12` (one
  entry). **Issue:** a control that implies a choice that does not exist. **Suggestion:** show the source as a
  static label, or remove the control.
- **U-11 (low)**: Compact and small-price formats have edge cases. **Evidence:**
  `CryptoDashboard.Application/Formatting/PriceFormatting.cs:21-33` (the unit is chosen from the unscaled value, so 999,999,999
  becomes "1,000.00M"), `:8-11` (values just below 1 are rounded with up to six decimals, so 0.99999999 shows
  "1.0000" while the branch is the one for values below 1). **Issue:** a visible rounding artefact at the unit
  boundary. **Suggestion:** choose the unit after rounding, and choose the price branch after rounding too.
- **U-12 (low)**: A small negative change may display as "-0.00%" in red. **Evidence:**
  `CryptoDashboard.Application/Formatting/PriceFormatting.cs:13-16` (sign from `>= 0`, value formatted with `0.00`),
  `CryptoDashboard.Presentation/Services/PriceStyle.cs:6-7` (red for any value below zero). **Issue:** a change of -0.004 percent
  reads as a red zero. Needs verification of the decimal formatting output. **Suggestion:** round first, then
  choose the sign and the colour.
- **U-13 (low)**: The "Change over All" figure uses a different baseline from the other ranges. **Evidence:**
  `CryptoDashboard.Presentation/Pages/CoinDetail.razor:262` (`start > 0 ? close before the window : first open`). **Issue:** for shorter ranges
  the change is close to close, for "All" it is first open to latest close. **Suggestion:** use the same
  convention for every range and say which one in the stat label.
- **U-14 (low)**: The eight navigation items wrap onto several lines on narrow screens rather than collapsing.
  **Evidence:** `CryptoDashboard.Presentation/Layout/MainLayout.razor:13-22`; `wwwroot/css/app.css:205-208` (`flex-wrap: wrap`). **Issue:** the
  header takes a lot of vertical space on a phone. Not rendered (needs verification). **Suggestion:** collapse
  the menu below a breakpoint with a disclosure button.
- **U-15 (low)**: "n/a" in the trigger columns does not say why. **Evidence:** `CryptoDashboard.Presentation/Pages/Home.razor:112`, `:126`;
  `CryptoDashboard.Domain/Simulation/TradingSignals.cs:88-90` (no optimal defaults or no candles), `:134-139` (already past the
  level, or never reached within the search limit). **Issue:** three different reasons share one word.
  **Suggestion:** show a short reason in the cell's tooltip text, or in the "Based on" line.
- **U-16 (low)**: The Simulator's Auto and Run buttons are disabled during optimization, with no cancel.
  **Evidence:** `CryptoDashboard.Presentation/Pages/Simulator.razor:111-114` (`disabled="@_optimizing"`), `:118-128` (progress bar). **Issue:**
  a long search cannot be stopped. **Suggestion:** a Cancel button that sets a cancellation token checked in
  `StrategyOptimizer.SearchAsync` (`CryptoDashboard.Domain/Simulation/StrategyOptimizer.cs:25` yields every 100 evaluations, so
  a check there is cheap).

### Accessibility

- **A-01 (medium)**: Form controls remove the browser focus outline and rely on a faint shadow. In Windows forced
  colours modes the shadow is not drawn, so keyboard focus can disappear. **Evidence:**
  `wwwroot/css/app.css:809-812` (`box-shadow` at 25 percent opacity), `:815-816` (`outline: none` on
  `focus-visible`), `:828-830`, `:833-836` (`outline: none` on the form controls). **Suggestion:** keep an outline
  (for example `outline: 2px solid` in a system colour) on `:focus-visible`, and keep the shadow as an extra.
- **A-02 (medium)**: Simulator status and results are not announced. **Evidence:** `CryptoDashboard.Presentation/Pages/Simulator.razor:118-128`
  (optimizer text and percentage change without a live region), `:133-135` (error alert without `role="alert"`).
  The Settings page does this correctly: `CryptoDashboard.Presentation/Pages/Settings.razor:78`, `:84` (`role="status"`, `role="alert"`).
  **Suggestion:** give the Simulator error `role="alert"`, and a polite status region for the optimizer text and the
  result summary.
- **A-03 (medium)**: The market-cap history chart has no text alternative. **Evidence:**
  `CryptoDashboard.Presentation/Pages/MarketCap.razor:77-103` (one `SfChart` with no table or description for the series). **Issue:** the chart
  is the only way to read the total over time. **Suggestion:** add a visually hidden table with the same range, or a
  summary sentence with the first, last, highest and lowest values.
- **A-04 (medium)**: The trigger explanations and the column meanings are available only as `title` tooltips.
  **Evidence:** `CryptoDashboard.Presentation/Pages/Home.razor:80-81`, `:105`, `:119`; `CryptoDashboard.Presentation/Pages/Simulator.razor:112`; `CryptoDashboard.Presentation/Pages/MarketCap.razor:57`.
  **Issue:** `title` text is not reliably available to keyboard users or on touch screens, and not always announced.
  **Suggestion:** show the explanation as visible helper text under the table, or as a button that toggles an
  element linked with `aria-describedby`.
- **A-05 (medium)**: Columns are hidden at smaller widths with no way to reach them. **Evidence:**
  `CryptoDashboard.Presentation/Pages/Home.razor:76-79` (30d, day high and low, volume are `d-none` below `lg` or `xl`), `CryptoDashboard.Presentation/Pages/CoinDetail.razor:126`
  and `:139` (volume hidden below `md`), `CryptoDashboard.Presentation/Pages/ForecastPage.razor:145-146` and `:157-158` (low and high band
  hidden below `md`). **Issue:** on a phone the day high and low, and the forecast band, are not visible anywhere.
  **Suggestion:** show the hidden values in an expandable row, or in the card above the table.
- **A-06 (low)**: The candle chart uses colour alone for up and down days. **Evidence:**
  `CryptoDashboard.Presentation/Pages/CoinDetail.razor:99-106` (`BullFillColor` and `BearFillColor`). **Issue:** the daily table below the chart
  carries the same numbers, so this is partly covered. **Suggestion:** mention the colour meaning in the chart hint.
- **A-07 (low)**: Several data tables have no caption and their header cells have no scope. **Evidence:**
  `CryptoDashboard.Presentation/Pages/Simulator.razor:148-155` (optimizer table), `:365-373` (trades table), `CryptoDashboard.Presentation/Pages/CoinDetail.razor:126` (daily
  table; no caption, verified by search), `CryptoDashboard.Presentation/Pages/ForecastPage.razor` (forecast table; no caption, verified by
  search). **Suggestion:** add a visually hidden `<caption>` and `scope="col"` to each header cell.
- **A-08 (low)**: The dismiss control of the unhandled-error panel is a glyph in a `span`, with no name and no
  role. **Evidence:** `CryptoDashboard/wwwroot/index.html:35`. **Suggestion:** use a `button` with an `aria-label`
  and a plain "x" glyph.
- **A-09 (low)**: The Settings tabs have the tab roles, but no arrow-key navigation. **Evidence:**
  `CryptoDashboard.Presentation/Pages/Settings.razor:17-30` (`role="tab"` buttons, no key handler). **Suggestion:** roving `tabindex` and
  Left and Right arrow handling, as the ARIA tabs pattern expects.
- **A-10 (low)**: The assistant is a third-party component whose keyboard and screen-reader behaviour is not
  checked. **Evidence:** `CryptoDashboard.Presentation/Components/AssistantChat.razor:39-41` (`SfAIAssistView`), the heading at `:30` is the only
  name. **Suggestion:** test with a screen reader and add an accessible name to the component.
- **A-11 (low)**: Each coin row on the dashboard has two links to the same page, the name and the "Chart" button.
  **Evidence:** `CryptoDashboard.Presentation/Pages/Home.razor:91` and `:130` (the button's `aria-label` is "Chart of <name>"). **Issue:** two tab
  stops per row. **Suggestion:** keep one link, and make the name link non-focusable or the button a sibling.
- **A-12 (low)**: Contrast has not been measured. **Evidence:** `wwwroot/css/app.css:212-218` (navigation text at 82
  percent white on the header), and the muted text colours. **Suggestion:** measure the pairs with a contrast tool
  and adjust where they fall below 4.5:1 for body text.

### Functionality (missing or possible features)

- **F-01 (medium)**: The forecast page gives no evidence of how accurate the model has been. **Evidence:**
  `CryptoDashboard.Application/Forecasting/IPriceForecaster.cs:14` (the port returns only the forecast); `CryptoDashboard.Presentation/Pages/ForecastPage.razor:17-22`
  (no evaluation shown); no backtest is visible in the forecaster's public surface (needs verification of the
  full class). **Suggestion:** backtest the last 30 to 90 days, and show the error against a "no change" baseline
  next to the forecast.
- **F-02 (medium)**: Simulated trades cannot be exported, and the trade table has no fee column. **Evidence:**
  `CryptoDashboard.Presentation/Pages/Simulator.razor:357-373` (trade table: date, action, price, quantity, amount, portfolio after);
  `CryptoDashboard.Domain/Simulation/TradeSimulator.cs:110-127` (the fee is folded into the amounts, with no fee field); the history
  page already exports CSV and Excel (`CryptoDashboard.Presentation/Pages/PriceHistoryPage.razor:88-93`, `:222-228`). **Suggestion:** a CSV of
  the trades using the same download path, plus a fee column.
- **F-03 (medium)**: The simulator reports few metrics and has one benchmark. **Evidence:**
  `CryptoDashboard.Domain/Simulation/TradeSimulator.cs:12` and `:79-86` (return, drawdown, trade count only); `CryptoDashboard.Presentation/Pages/Simulator.razor:162-220`
  (the stat cards); the benchmark is buy and hold only. **Suggestion:** add time in the market, total fees paid, a
  dollar-cost-averaging benchmark, and an optional slippage input.
- **F-04 (medium)**: Only six coins are embedded, and a visitor or maintainer cannot add one without code changes.
  **Evidence:** `CryptoDashboard.Infrastructure/Prices/EmbeddedPriceHistory.cs:14-22`, `CryptoUpdater/Program.cs:35` (the fixed list);
  `CryptoDashboard.Presentation/Pages/Settings.razor:151` (choices come only from the embedded coins). **Suggestion:** one coin manifest read by
  the updater and the app (see C-02), then a documented way to add a coin.
- **F-05 (low)**: The triggers cannot be copied or turned into alerts. **Evidence:** `CryptoDashboard.Presentation/Pages/Home.razor:139-142`
  (explanation only, no action). **Suggestion:** a "copy levels" button first; browser notifications later, with
  the caveat that the data is daily.
- **F-06 (low)**: There is no dark mode. **Evidence:** `wwwroot/css/app.css:61` (`color-scheme: light`).
  **Suggestion:** a `prefers-color-scheme` theme, or a setting.
- **F-07 (low)**: The site offers USD only, in English only. **Evidence:** `$` is written into the markup on every
  price (for example `CryptoDashboard.Presentation/Pages/Home.razor:94`); `wwwroot/js/gemini-nano.js:8-12` (English input and output only).
  **Suggestion:** label the currency in one place, and state the English-only limit on the AI page.
- **F-08 (low)**: The simulator's address bar carries the settings, but there is no control to copy the link.
  **Evidence:** `CryptoDashboard.Presentation/Pages/Simulator.razor:568` (`SyncUrl`). **Suggestion:** a "Copy link" button.
- **F-09 (low)**: The price history table cannot be filtered by date or searched; it has only a pager.
  **Evidence:** `CryptoDashboard.Presentation/Pages/PriceHistoryPage.razor:143-146`. **Suggestion:** a date range filter, which the exports
  could also respect.

### Architecture and code design

- **C-01 (medium)**: The simulator page holds the whole workflow in its code block: state, strategy construction,
  optimizer orchestration, URL handling and chart data. **Evidence:** `CryptoDashboard.Presentation/Pages/Simulator.razor:396-808` (about 410
  lines of code; the markup is 1-395). **Suggestion:** move the run and optimize steps into an Application use case
  that returns a view model, and keep the page as rendering and binding.
- **C-02 (medium)**: The coin list is written in at least six places. **Evidence:**
  `CryptoDashboard.Infrastructure/Prices/EmbeddedPriceHistory.cs:14-22` (names), `CryptoUpdater/Program.cs:35` (symbols),
  `CryptoDashboard.Domain/Simulation/OptimalDefaults.cs:20-28`, `CryptoDashboard.Application/Prices/CirculatingSupply.cs:13-21`,
  `CryptoDashboard.Application/Prices/DisplayedCoins.cs:12` (default selection), `.github/workflows/ci.yml:53` (symbols checked in the
  build). **Issue:** adding or renaming a coin needs edits in every place, and a missed place fails late.
  **Suggestion:** one coin manifest (symbol, name, supply, defaults) read by the updater, the app and CI.
- **C-03 (medium)**: The live price stack is built and registered but nothing uses it. **Evidence:**
  `CryptoDashboard.Infrastructure/DependencyInjection.cs:28-30` (three feeds registered), `CryptoDashboard.Application/DependencyInjection.cs:21`
  (`LivePriceService`), `CryptoDashboard.Application/Prices/LivePriceService.cs:21-60` (`Start`, `Latest`, `Changed`; no caller in
  the Presentation or host). **Issue:** about 420 lines of feed and parser code (line counts) are compiled into the client, and their
  behaviour is untested in the UI. **Suggestion:** wire it into one page with a clear status, or remove it from the
  build until it is used (see U-02).
- **C-04 (medium)**: The trigger levels re-implement the RSI thresholds separately from the strategy. **Evidence:**
  `CryptoDashboard.Domain/Simulation/TradingSignals.cs:93-107` (own RSI thresholds and a stateless search), against
  `CryptoDashboard.Domain/Simulation/TradingStrategies.cs:103-128` (the stateful rule). **Issue:** the two can diverge, which is how
  the held-position case (U-01) gets through. **Suggestion:** derive the levels from the strategy's own decision
  function, or build the level from the strategy's replayed state, and add a test that pins both to the same
  decisions.
- **C-05 (medium)**: The money-supply series is downloaded every hour and embedded, but no page or assistant tool
  uses it. **Evidence:** `CryptoDashboard.Application/Economy/IMoneySupplyHistory.cs:6`, `CryptoDashboard.Infrastructure/Economy/EmbeddedMoneySupply.cs:12`
  (no consumer in the Presentation or the tools, searched); `CryptoUpdater/Program.cs:166-224` (the hourly FRED
  download). **Issue:** an unused data path that costs an external request per run and an embedded file.
  **Suggestion:** use it on the market-cap page (as a context series), or drop it from the updater and the build.
- **C-06 (low)**: The range buttons are defined three times. **Evidence:** `CryptoDashboard.Presentation/Pages/CoinDetail.razor:159`,
  `CryptoDashboard.Presentation/Pages/MarketCap.razor:180`, `CryptoDashboard.Presentation/Pages/Simulator.razor:406` (each with its own `RangeOption` record and table).
  **Suggestion:** one shared `ChartRange` type in the Presentation.
- **C-07 (low)**: The host registers a scoped `HttpClient` that nothing injects. **Evidence:**
  `CryptoDashboard/Program.cs:26`; the only other `HttpClient` uses in non-test code create their own
  (`CryptoDashboard.Infrastructure/DependencyInjection.cs:40`, `CryptoUpdater/Program.cs:65`). **Suggestion:** remove the
  registration, or use it for the HTTP assistant so that it has one place to set a timeout. Needs verification that
  no code outside the searched files injects it.
- **C-08 (low)**: The Presentation test project references the host project, so that it can test the configuration
  binding. **Evidence:** `CryptoDashboard.Presentation.Tests/CryptoDashboard.Presentation.Tests.csproj` (the
  `ProjectReference` to `CryptoDashboard.csproj`, with the comment on `GeminiNanoConfiguration`); the binding lives
  in `CryptoDashboard/Configuration/GeminiNanoConfiguration.cs:10-30`. **Suggestion:** move the binding next to
  `GeminiNanoSettings` in the Infrastructure, behind a small function that takes an `IConfiguration`, and drop the
  host reference from the test project.
- **C-09 (low)**: The application does not log. Failures are swallowed or shown as text. **Evidence:**
  `CryptoDashboard.Infrastructure/Assistant/BrowserGeminiNano/BrowserGeminiNanoClient.cs:43-46` (any exception becomes "unavailable"),
  `:29-31`, `:113-115`; `ILogger` and logging providers are not used in the app (searched). **Suggestion:** inject
  `ILogger` in the adapters, and log the exception, with the availability word still returned.
- **C-10 (low)**: Invalid configuration falls back silently. **Evidence:**
  `CryptoDashboard/Configuration/GeminiNanoConfiguration.cs:17-19` (an unknown `Transport` becomes the browser
  transport), `:26-28` (an invalid `MaxToolRounds` becomes the default). **Suggestion:** log a warning, and show the
  effective configuration on the AI model page.

### Data and price history

- **D-01 (high)**: The newest candle is still open when it is written, and the site presents it as a final close.
  **Evidence:** all six candle files end with the row for 2026-11-29 (read-only check); `wwwroot`-embedded
  `updated.txt` reads `2026-11-29 08:39:09 UTC`; `CryptoUpdater/Program.cs:12-13` (the header says the run refreshes
  "the latest, still-open day"), `:69-70` (today is the current UTC date), `:136-140` (the fetch runs up to today),
  `:237` (`period2` is the day after today, so today's row is included). Presentation: `CryptoDashboard.Presentation/Pages/Home.razor:41-43`
  ("Latest candle", "Most recent trading day"), `:95-96` ("24h" and "7d" compare the latest candle with the close 1 and 7 candles earlier),
  `:108` and `:122` ("Based on the <latest date> close"); `CryptoDashboard.Presentation/Pages/MarketCap.razor:43` and `:213` (latest candle),
  `CryptoDashboard.Domain/Prices/CoinPrice.cs:14-24` (`ChangePercent`). **Issue:** the 24h change compares a partial day with the
  previous close, and the trigger levels are based on a close that is not yet final. **Suggestion:** smallest: exclude
  the current UTC day from the stored series, and show the latest closed day and its date. Larger: store an
  "is final" flag per row, show "today so far" separately, and recompute the 24h change over closed days only.
- **D-02 (high)**: Data reaches `main` with no check of its content. Six rows in five of the six files fail the
  basic OHLC rule (the close must lie between the low and the high). **Evidence:** the read-only check found one or
  two such rows in each of ADA, BTC, DOGE, SOL and XRP, all dated 2026-11-28 or 2026-11-29; ETH has none (for example ADA 2026-11-29: low 0.14189824, close 0.14176;
  BTC 2026-11-29: low 58689.113, close 58676.1). The updater writes without any check: `CryptoUpdater/Program.cs:138-163`
  (no validation of order, duplicates, OHLC, row count or size of change); `.github/workflows/update-prices.yml:47-75`
  (the PR is merged with `--auto`, or directly if auto-merge refuses, and the workflow runs no data check).
  The cause of the OHLC rows is not verified; the float conversion (`Program.cs:297-305`) is monotone, so it is an
  unlikely cause. **Suggestion:** a validation step in the updater that fails on OHLC violations, shrinking row counts,
  unsorted or duplicate dates; flags (but does not reject) moves above a set threshold; and branch protection that
  requires the CI checks before any merge. Drop the direct-merge fallback.
- **D-03 (medium)**: One failing coin blocks the update of every coin. **Evidence:** `CryptoUpdater/Program.cs:74-88`
  (failures are counted and the loop continues), `:110` (the exit code is 1 when any coin failed),
  `.github/workflows/update-prices.yml:36-38` (the step fails, so the later PR step is skipped). The files written
  for the other coins are not committed. **Suggestion:** commit the coins that succeeded and report the failures in
  the PR body, or keep the behaviour and document it in the README.
- **D-04 (medium)**: The deploy may start before the new data is on `main`, and a merge made with the workflow token
  may not trigger a deploy. **Evidence:** `.github/workflows/update-prices.yml:66-69` (`gh pr merge --auto` returns
  success when auto-merge is only enabled), `:73-75` (`gh workflow run deploy.yml` runs immediately after), `:71-72`
  (the comment says that pushes and merges made with `GITHUB_TOKEN` do not trigger other workflows). **Issue:** the
  site can be deployed without the new prices, and the merge may not start a deploy. Needs verification from the
  Actions run history and the repository's branch protection. **Suggestion:** wait for the merge (poll the PR state)
  before dispatching the deploy, or merge with a GitHub App token whose push does start the deploy workflow.
- **D-05 (medium)**: Historical rows are overwritten silently. **Evidence:** `CryptoUpdater/Program.cs:118-133`
  (the stored rows are read into a map), `:140-144` (fetched rows replace them by date), `:150-159` (the file is
  rewritten), `:161` (the log reports only a count of rows). **Issue:** a revised value for an old day replaces the
  old one without a record, and only git history shows it. **Suggestion:** log each changed row that is older than
  two days, with the old and new values, and fail the PR check if any old row changed by more than a threshold.
- **D-06 (medium)**: The stored optimal parameters are not regenerated when the data changes, and no test checks
  them against the data. **Evidence:** `CryptoDashboard.Domain/Simulation/OptimalDefaults.cs:12-15` (computed on the 2026-11-28
  history, "must be recalculated when the price history is updated"), `:20-28` (hand-copied values);
  `CryptoDashboard.Domain.Tests/OptimalDefaultsTests.cs:29-41` (checks only that the values are inside the search
  grid). **Suggestion:** a small generator command that writes this file from the optimizer, and a test (or a
  scheduled job) that recomputes the optimum on the embedded data and reports a difference.
- **D-07 (medium)**: The market-cap history applies today's circulating supply to every past day. **Evidence:**
  `CryptoDashboard.Application/Prices/MarketCapitalization.cs:62-80` (each close is multiplied by the same supply), `CryptoDashboard.Presentation/Pages/MarketCap.razor:77`
  ("Total market capitalization over time") and `:206-207`. **Issue:** the chart shows a size that the coins did not
  have in earlier years, and the page does not say so. **Suggestion:** label it "at today's supply", or store a
  dated supply series.
- **D-08 (medium)**: Circulating supply is hand-maintained, has no date and no source. **Evidence:**
  `CryptoDashboard.Application/Prices/CirculatingSupply.cs:3-9` (the remarks say the values are approximate and must be updated by
  hand), `:13-21` (the values); `CryptoDashboard.Presentation/Pages/MarketCap.razor:165-166` (approximate, not live). **Suggestion:** store an
  "as of" date and a source for each value, and show both on the page; check the source's terms before automating.
- **D-09 (low)**: Large daily moves are not flagged anywhere. **Evidence:** read-only check: for example DOGE
  2021-01-27 to 2021-01-28 (close 0.0075 to 0.034, about +355 percent), ADA 2021-05-18 to 2021-05-19 (close 2.00 to
  1.48). These are plausible for those periods but unverified against the source. **Suggestion:** flag them in the
  updater (see D-02) rather than reject them.
- **D-10 (low)**: The volume unit is not clear. **Evidence:** `CryptoDashboard.Presentation/Pages/Home.razor:79` and `CryptoDashboard.Presentation/Pages/CoinDetail.razor:126`
  ("Volume (USDT)"); `CryptoUpdater/Program.cs:287-289` (the Yahoo volume is written as given). The magnitudes
  (about 12 billion for BTC on 2026-11-29) suggest a dollar amount, which would not be USDT. Needs verification of the
  Yahoo field. **Suggestion:** label it "Volume (USD)" once verified, and document the source's unit in the README.
- **D-11 (low)**: Prices pass through a 32-bit float before they are written. **Evidence:**
  `CryptoUpdater/Program.cs:297-305` (the comment explains the reasoning). A float keeps about seven significant
  digits, which is enough for the two-decimal prices shown, but the stored decimals are not exactly the values
  Yahoo sent. Needs verification of the source precision. **Suggestion:** parse the JSON as `decimal` directly
  (`GetDecimal`), and keep the float workaround only if the source needs it.
- **D-12 (low)**: One malformed line fails a whole coin, and every page that uses the history. **Evidence:**
  `CryptoDashboard.Infrastructure/Prices/PriceHistoryCsv.cs:10-19` (`decimal.Parse` throws on a bad field), `:23-37`;
  `CryptoDashboard.Infrastructure/Prices/EmbeddedPriceHistory.cs:55-73` (no `try` around the load; the `Lazy` caches the exception).
  **Suggestion:** skip and log bad lines at load time, and let the data tests (T-06) fail the build instead.

### Performance

- **P-01 (medium)**: The auto-optimizer runs 4,026 full simulations on the browser's only thread. **Evidence:**
  `CryptoDashboard.Domain/Simulation/StrategyOptimizer.cs:28-43` (SMA grid: fast 2 to 60, slow 10 to 250 in steps of 5, slow above
  fast, which gives 2,605 sets), `:45-58` (RSI grid, 1,421 sets), `:25` (yields every 100 evaluations); the SMA
  and RSI arrays are rebuilt for every set, in `CryptoDashboard.Domain/Simulation/TradingStrategies.cs:57-68` and `:103-106`.
  **Issue:** the page is responsive between yields, but the run time is not measured (needs verification).
  **Suggestion:** cache the indicator arrays per period (the periods repeat across the grid); measure with a
  stopwatch in a test build; offer a coarser grid for the first pass.
- **P-02 (low)**: All six history files and the money-supply file are decompressed and parsed on first use.
  **Evidence:** `CryptoDashboard.Infrastructure/Prices/EmbeddedPriceHistory.cs:55-73` (every coin in the list is loaded in one pass).
  **Suggestion:** load per coin on first request.
- **P-03 (medium)**: The download size is not tracked, and several large libraries sit in the same payload.
  **Evidence:** the six candle files total about 347 KB compressed (read-only size check); `CryptoDashboard.Infrastructure/CryptoDashboard.Infrastructure.csproj`
  references `Microsoft.ML`, `DocumentFormat.OpenXml` and `Microsoft.JSInterop`; the Syncfusion assemblies are in the
  Presentation; `.github/workflows/ci.yml:47-48` publishes without recording any size. **Issue:** no budget or
  trend, so a library added later can double the first load unseen. **Suggestion:** record the published size in CI
  with a limit; lazy-load the ML.NET and OpenXml assemblies on the pages that need them.
- **P-04 (low)**: Charts are recreated on every range or run change. **Evidence:** `CryptoDashboard.Presentation/Pages/CoinDetail.razor:84`
  (`@key` includes the range), `CryptoDashboard.Presentation/Pages/Simulator.razor:295` (`@key="_runId"`), `CryptoDashboard.Presentation/Pages/ForecastPage.razor:97`
  (`@key` includes the horizon). **Suggestion:** update the series data instead, where the chart allows it.

### Security and privacy

- **S-01 (medium, latent)**: The settings model can carry a bearer token that the browser sends to the endpoint,
  and the file that holds the settings is public. **Evidence:** `CryptoDashboard.Infrastructure/Assistant/GeminiNanoSettings.cs:29-30`
  ("sent as a bearer token when not empty"); `CryptoDashboard/wwwroot/appsettings.json:8` (`"ApiKey": ""`);
  `CryptoDashboard/Configuration/GeminiNanoConfiguration.cs:21`; `CryptoDashboard.Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs:34-37`.
  The same type's remark says not to put a secret there, so the risk is latent. **Issue:** any key placed in the
  published file is visible to every visitor. **Suggestion:** remove `ApiKey` from the browser build; for a key-based
  endpoint, route the call through a server-side proxy.
- **S-02 (medium)**: The Syncfusion licence key is published with the site. **Evidence:**
  `.github/workflows/deploy.yml:31-39` and `.github/workflows/ci.yml:23-31` (the key is written from a repository
  secret into `wwwroot/appsettings.json` before publishing); the published file is served as a static asset. The key
  itself is not copied here. **Issue:** the secret is not secret once published. Whether this is acceptable depends on
  the Syncfusion licence terms (needs verification). **Suggestion:** check the terms; if the key must stay private,
  move the licence check to a server that serves the client.
- **S-03 (medium)**: Analytics loads on the first page view, with no notice and no consent step. **Evidence:**
  `CryptoDashboard/wwwroot/index.html:15` (an async Google Tag Manager script in `<head>`) and `:16-20` (the
  `dataLayer` setup); `CryptoDashboard.Presentation/Pages/Disclaimer.razor:13-51` (no mention of analytics or local storage); `README.md:101-104`
  (the analytics section is in the README only). **Issue:** visitors in some regions need a notice, and the app has
  no privacy statement. **Suggestion:** add a privacy page that names the analytics and the local storage, and load
  the tag only after a consent choice, or use the consent mode of the tag manager.
- **S-04 (low)**: The AI page says chat questions and prices "never leave this device", which is absolute.
  **Evidence:** `CryptoDashboard.Presentation/Pages/AiModel.razor:16-18`. The same page loads the analytics script (S-03), so the sentence needs
  checking against what the browser sends (needs verification). **Suggestion:** say "the answers come from this
  browser's model; the chat text is not sent to the site's server", once verified.
- **S-05 (low)**: Raw error text reaches visitors. **Evidence:** `CryptoDashboard.Presentation/Components/AssistantChat.razor:73-81` (the exception
  message is shown in the chat), `CryptoDashboard.Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs:42-45` (the first 300 characters
  of the endpoint's error body are part of the message). **Suggestion:** show a short message in the chat, and send
  the detail to the console or the logger (C-09).
- **S-06 (low)**: The HTTP transport accepts any endpoint scheme, including plain HTTP to a remote host.
  **Evidence:** `CryptoDashboard.Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs:29` (the endpoint is used as given);
  `CryptoDashboard.Infrastructure/Assistant/GeminiNanoSettings.cs` (default `http://localhost:8080/v1`). **Suggestion:** reject
  non-HTTPS endpoints except loopback addresses, with a clear message on the AI model page.
- **S-07 (low)**: No content security policy is set. **Evidence:** `CryptoDashboard/wwwroot/index.html:1-41` (no
  `Content-Security-Policy`; a third-party script is loaded at `:15`, and an inline script is present at `:16-20`).
  GitHub Pages cannot set headers. **Suggestion:** a `<meta http-equiv="Content-Security-Policy">` that allows the
  named origins and the inline hashes.
- **S-08 (medium)**: The job that downloads prices and opens the pull request holds write permissions for the whole
  job, and runs third-party code. **Evidence:** `.github/workflows/update-prices.yml:14-17` (`contents`,
  `pull-requests` and `actions` set to write), `:31-38` (the same job restores NuGet packages and runs the updater).
  **Issue:** a compromised package would run with a token that can push and merge. **Suggestion:** split the job into
  a read-only download job that uploads the data as an artifact, and a write job that only commits it; keep the
  write permissions on the second job.
- **S-09 (low)**: Actions are referenced by major tags rather than commit SHAs. **Evidence:**
  `.github/workflows/update-prices.yml:27` and `:32`, `deploy.yml:24-27` and `:59-70`, `ci.yml:16-19` and `:61`.
  Dependabot covers GitHub Actions weekly (`.github/dependabot.yml`). **Suggestion:** pin to SHAs, with the tag in a
  comment.

### Testing and CI

- **T-01 (medium)**: The deploy does not wait for the tests. **Evidence:** `.github/workflows/deploy.yml:3-6` (runs on
  every push to `main`), `:17-89` (no test step and no dependency on the CI workflow); `ci.yml:3-7` runs on the same
  push in parallel. **Suggestion:** make the deploy depend on a passing test run, for example by running the tests in
  the deploy workflow before publishing, or by using `workflow_run` on a successful CI.
- **T-02 (medium)**: The browser scenarios cover navigation and copy, not most of the behaviour. **Evidence:** 13
  scenarios in `CryptoDashboard.Scenarios.Tests/Features/*.feature`; none covers Settings (coins or data sources),
  the simulator's Run, Auto or export, the market-cap page, the price history export, changing the coin on the
  forecast, the Gemini Nano download, or the assistant's answers. **Suggestion:** add scenarios for those, starting
  with the settings and the simulator Run.
- **T-03 (medium)**: No accessibility check is automated. **Evidence:** no axe or similar package in
  `CryptoDashboard.Scenarios.Tests` (searched the project files). **Suggestion:** run an axe-core check
  on each page after load in the browser scenarios, and fail on serious violations.
- **T-04 (medium)**: The browser scenarios run at one desktop size only. **Evidence:**
  `CryptoDashboard.Scenarios.Tests/Support/BrowserSession.cs:19-27` (no viewport is set; the default is used).
  **Suggestion:** one scenario at a phone width (for example 390 pixels) for the navigation and the dashboard table.
- **T-05 (medium)**: The updater has no tests. **Evidence:** `CryptoDashboard.slnx:10` (only the project is listed,
  no test project); the parsing and the merge logic in `CryptoUpdater/Program.cs:124-133` and `:232-305` is untested.
  **Suggestion:** move the parsing into a small library, and test it with recorded responses and the CSV format.
- **T-06 (medium)**: No test checks the invariants of the embedded data. **Evidence:**
  `CryptoDashboard.Infrastructure.Tests/PriceHistoryTests.cs:11-80` (tests for parsing, the header, the loader and the
  update time). None checks sort order, duplicates, OHLC consistency or the open-day row. **Suggestion:** add tests
  for these on each embedded file. The OHLC check would fail on the current data (D-02), so decide whether to fix
  or document the rows first.
- **T-07 (medium)**: No trigger test covers a strategy that already holds the coin. **Evidence:**
  `CryptoDashboard.Domain.Tests/TradingSignalsTests.cs:43-102` (five `NextBuyAndSell` tests; none starts from an
  invested state, and a search for "holding" or "position" in that file finds nothing). **Suggestion:** a test that
  shows no buy level while the RSI rule holds the coin (this would fail today, see U-01).
- **T-08 (medium)**: The Presentation tests cover helper classes only, so page logic has no test below the browser
  level. **Evidence:** `CryptoDashboard.Presentation.Tests` has 12 test methods and `SimulatorLinkTests.cs` and
  `PresentationTests.cs` test helper functions. **Suggestion:** add component tests (for example bUnit) for the
  Simulator state, the forecast coin change and the settings save path.
- **T-09 (low)**: Any console error fails a scenario, including errors from third-party resources. **Evidence:**
  `CryptoDashboard.Scenarios.Tests/Support/BrowserSession.cs:19-23`. **Suggestion:** an allow-list of known third-party
  messages, with the rest still failing.
- **T-10 (low)**: The legal copies must match the root files, but no check enforces it. **Evidence:** `README.md`
  (the sentence on the copies); `wwwroot/legal/THIRD-PARTY-NOTICES.txt` and `wwwroot/legal/LICENSE.txt` are identical
  to the root files today (checked with `cmp`). **Suggestion:** a `cmp` step in CI.

### Documentation

- **G-01 (high)**: The forecast page says the model uses ML.NET singular spectrum analysis (SSA). The code trains a
  linear regression with the SDCA trainer. **Evidence:** `CryptoDashboard.Presentation/Pages/ForecastPage.razor:19` ("with ML.NET singular spectrum
  analysis (SSA)"); `CryptoDashboard.Infrastructure/Forecasting/MlNetPriceForecaster.cs:15-16` ("a linear regression trained with
  ML.NET's SDCA trainer"), `:26-27` (the SSA trainers do not run in WebAssembly); `README.md` (the Price forecast
  section describes the SDCA model). **Issue:** the page misdescribes the method of the figure it shows.
  **Suggestion:** change the copy to "a linear regression on past daily returns (ML.NET SDCA)".
- **G-02 (medium)**: The forecast band is described as the model's own band. The code says the band is not learned.
  **Evidence:** `CryptoDashboard.Presentation/Pages/ForecastPage.razor:90` ("The model's band of likely closes, not a guarantee");
  `CryptoDashboard.Infrastructure/Forecasting/MlNetPriceForecaster.cs:21-23` ("The 95% band is not learned. It is the recent realized
  volatility ... scaled by the square root of the horizon"). **Suggestion:** "A range from the last 30 days of
  volatility, not from the model."
- **G-03 (medium)**: The README describes the price update as a manual step, but a workflow runs it hourly. The git
  history does not show an hourly cadence. **Evidence:** `README.md` (the "Updating the prices" section says to run
  the updater and commit); `.github/workflows/update-prices.yml:4-7` (cron at 7 minutes past every hour);
  `git log` for `CryptoDashboard.Infrastructure/Data` since 2026-11-20 shows three update commits (18:10, 00:28 and
  08:39 UTC). The reason for the gaps is not verified (it could be skipped scheduled runs, or
  no change; the Actions history was not read). **Suggestion:** state the schedule and the manual path in the README,
  and check the Actions history before the schedule is described as hourly.
- **G-04 (low)**: The README says that re-running the updater "only fetches new days". The updater also re-fetches
  the last stored day and the open day. **Evidence:** `README.md:27`; `CryptoUpdater/Program.cs:12-13` and `:136`.
  **Suggestion:** say "fetches the days that are missing, and refreshes the last two days".
- **G-05 (medium)**: The disclaimer does not explain that the optimal values were fitted to the same history, or that
  the AI answers can be wrong. **Evidence:** `CryptoDashboard.Presentation/Pages/Disclaimer.razor:13-20` (general "not financial advice" text
  only); `CryptoDashboard.Presentation/Pages/Home.razor:145-148` ("based on past prices only", without the in-sample fit); the simulator does say it
  (`CryptoDashboard.Presentation/Pages/Simulator.razor:96` and `:174`). **Suggestion:** add a short paragraph to the disclaimer on backtests and
  in-sample fitting, and a line on the assistant's answers being model output that may be wrong.
- **G-06 (low)**: The scenario test prerequisites are not documented. **Evidence:** `README.md:33-36` (`dotnet test`
  only), `.github/workflows/ci.yml:41-42` (the Playwright Chromium install from the build output, with PowerShell).
  **Suggestion:** a short "Testing" section with the install command.
- **G-07 (low)**: `Documentation/` contains a single review and no index. **Evidence:** the tracked files under
  `Documentation/`. **Suggestion:** a `Documentation/README.md` that lists the reviews and the runbooks.
- **G-08 (low)**: The README's legal sentence names `LICENSE` and `THIRD-PARTY-NOTICES.txt`, but the copy under
  `wwwroot/legal` is `LICENSE.txt`. **Evidence:** `README.md` (the License section); `CryptoDashboard/wwwroot/legal/`
  (file listing). **Suggestion:** name the files the same way in both places.

## Prioritised next steps

1. **D-01** Stop presenting the open day as the latest close. Exclude it from the stored series or flag it, and base the
   24h change and the triggers on closed days.
2. **D-02** Add a data validation step (OHLC, order, duplicates, row count, large moves flagged) to the updater, and
   require the CI checks before any data merge.
3. **U-01** Show only the trigger that can change the current decision, and add the held-position test (T-07).
4. **U-02** Remove or reword the Settings copy about live price streaming until a page uses the feed.
5. **G-01** Correct the forecast page's description of the method (SSA to SDCA linear regression), and fix G-02 with it.
6. **D-04** Dispatch the deploy only after the data merge has completed, so that the site cannot be deployed without the new data.
7. **D-03** Let coins that succeed be committed when another coin fails, or report the failure in the PR.
8. **T-01** Gate the deploy on a passing test run.
9. **S-08** Split the price update job so that the job which runs third-party code has no write permission.
10. **S-03** Add a privacy notice, and load the analytics only after a consent choice.
