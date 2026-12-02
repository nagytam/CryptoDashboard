# Design review: CryptoDashboard

Basis: the tracked code at HEAD 5cb701b on branch main (working tree clean at the start of the review). Paths are
relative to the repository root and the line numbers refer to that commit. This version replaces the earlier review,
which was based on 343d1e1 and had untracked files in its working tree; that version stays in git history.

## Summary

CryptoDashboard is a static Blazor WebAssembly site with a clear layer structure (Domain, Application, Infrastructure,
Presentation, host), a price pipeline that refuses to publish suspicious candles, and careful financial wording: the
simulator, the forecast and the trigger viewer all say they describe the past and are not advice. The main
risks are in the newest features and in the data. The Volume column is labelled USDT for sources that report
base-coin units (D-01, high). The Gemini Nano HTTP transport reads an API key from the browser-side configuration
(S-01, high, latent). The alerts and their notices say USD while the default realtime feed quotes USDT (U-02). Alerts
fire only while the site is open in a tab (F-01). Corrupt local data is silently replaced on the next save (C-05).
Several accessibility gaps remain: charts have no text alternative (A-01), notices are announced twice (A-02), and
one delete button has no name (A-03). The browser scenarios do not cover the alerts' percentage and portfolio modes,
the updater has no tests, and the price-update pull requests are merged on unit tests alone (T-03, T-04).

Nothing was built, run in a browser, or tested in this review. Findings are based on reading the code and on
read-only searches.

Counts of findings by severity: **high 2** (D-01, S-01), **medium 29**, **low 28**. Total 59.

By category: Usability 9, Accessibility 7, Functionality 5, Architecture and code design 7, Data and price history 5,
Performance 4, Security and privacy 9, Testing and CI 8, Documentation 5.
S-09 is a note on a control that works, rated low so that it is not removed later; it is not a defect.

## Method and scope

Read: `README.md`; `.github/workflows/` (ci, deploy, deploy-azure, update-prices, dependabot); `CryptoDashboard/Program.cs`,
`CryptoDashboard/wwwroot/appsettings.json` (key names only), `index.html`, `manifest.json`, `css/app.css` (focus,
motion, theme and layout rules), `js/analytics.js` (identifiers not copied); `CryptoDashboard.Presentation/Layout`,
every page under `Pages/`, the components under `Components/` that the pages use, `Services/` (storage and
settings), `Localization/`, and the resource files (key counts and empty or identical values); the Domain simulation
and strategy code (`Simulation/*.cs`); the Application assistant ports and `Prices/`; Infrastructure's assistant,
forecast and realtime adapters (in part); the updater's validation (`CandleValidator`, `CryptoUpdater/Candles`);
the browser scenario feature files (scenario titles only) and the step file list; the test project inventory.

Checked and found resolved or no longer applicable since the earlier review: the duplicate `DataFreshness` classes
(one class remains, `CryptoDashboard.Application/Formatting/DataFreshness.cs:4`); the untracked `UpdaterRules` and
`ChartDataTable` files (not in the tree); the forecast backtest, which the forecast page now shows
(`Pages/ForecastPage.razor:141`); the web app manifest (`index.html:16`); the regulation snapshot date, shown on the
page (`Pages/Regulation.razor:23`); the re-arm control on fired alerts (`Pages/Alerts.razor:138-139`); the
warning-text contrast in the light theme (computed from the CSS values: the muted text is about 6.2:1 on the page background, so the earlier contrast finding is dropped);
the Syncfusion key is no longer in the repository file (`appsettings.json` has an empty value, written in the
deploy job only, `.github/workflows/deploy.yml:41-47`).

Not run: no build, no `dotnet test`, no Playwright or browser session, no screen reader, no mobile device, no
Lighthouse or axe run, no bundle-size measurement, no check of the GitHub branch protection settings or of Actions
run history. Anything that depends on these is marked `needs verification` or `needs measurement`.

## Findings

### Usability

- **U-01** (medium). Evidence: `CryptoDashboard.Presentation/Layout/MainLayout.razor:14-28` (14 links in one nav);
  `CryptoDashboard/wwwroot/css/app.css:207-221` (`.site-nav` scrolls horizontally with `overflow-x: auto`, and its
  scrollbar is hidden). Issue: on a narrow screen, most of the links are off screen and nothing shows that they
  exist. Suggestion: the smallest change is a visible scroll cue (a fade at the edge) or wrapping the nav. A better
  option is grouping the links into sections (Market, Tools, Personal, About) with a menu button on small screens.

- **U-02** (medium). Evidence: `CryptoDashboard.Domain/Prices/RealtimeSources.cs:12` (Binance quotes USDT);
  `CryptoDashboard.Application/Settings/AppSettings.cs:35` (Binance is the default realtime source);
  `CryptoDashboard.Presentation/Components/AlertWatcher.razor:123` and `:132` (notice text says "USD");
  `CryptoDashboard.Presentation/Pages/Alerts.razor:75` and `:176` ("Level in USD"). Issue: the live page names the quote
  currency of the selected feed (`Pages/LivePrices.razor:150-151`), but the alerts and their notices say USD
  even when the feed quotes USDT. Suggestion: take the label from the selected source's `Quote`, as the live page
  does, and write the same quote in the notice.

- **U-03** (medium). Evidence: `CryptoDashboard.Presentation/Pages/Home.razor:50-62` (stat cards "Buy signals" with
  the green `is-up` class and "Sell signals" with the red `is-down` class). Issue: the colours make the counts read as
  a bullish or bearish call. The counts come from parameters fitted to the full history (Home.razor:163 and :170 say
  so), and the chart hint says they are triggers, not orders. Suggestion: use the neutral card style for both counts
  and put the "triggers, not orders" line in the card's subtitle, not only in the paragraph below.

- **U-04** (medium). Evidence: `CryptoDashboard.Presentation/Pages/Simulator.razor:602-603` (SMA optimiser writes
  the fast and slow periods into the form) and `:612-614` (RSI optimiser writes its three values). Issue: the
  parameters the user typed are replaced at once, with no undo and no note of the earlier values. Suggestion: keep the
  previous values in a "Restore previous" action next to the result table, or show the optimiser result as a
  suggestion the user applies.

- **U-05** (medium). Evidence: `CryptoDashboard.Presentation/Components/Simulator/SimulatorControlPanel.razor:104-106`
  (the Optimise button is disabled while optimising, and there is no cancel control); `:116-124` (progress bar);
  `CryptoDashboard.Domain/Simulation/StrategyOptimizer.cs:63-75` (no `CancellationToken` parameter on
  `OptimizeSmaAsync` and `OptimizeRsiAsync`). Issue: a search of about a few thousand parameter sets cannot be
  stopped once started, and the user has to wait or reload the page. Suggestion: add a Cancel button that passes a
  `CancellationToken` down to the optimiser loop (the loop already yields every 100 evaluations,
  `StrategyOptimizer.cs:25`, so it can check the token there).

- **U-06** (low). Evidence: `CryptoDashboard.Presentation/Components/LanguageSelector.razor:48`
  (`NavigateTo(Navigation.Uri, forceLoad: true)`). Issue: a language change reloads the whole application, which resets
  every open form and the realtime streams. Suggestion: keep the reload only if the translations are not loaded
  at runtime; otherwise re-render with the new culture and call `StateHasChanged`. Needs verification of how much of
  the app caches the culture at start-up.

- **U-07** (low). Evidence: `CryptoDashboard.Presentation/Components/AlertWatcher.razor:15-37` (every notice is
  rendered as an inline alert and as a toast, and there is no cap on the number of notices). Issue: many alerts firing
  at once fill the page with duplicate messages. Suggestion: show one toast per notice and keep the inline list
  to the latest few, with a "Clear all" control.

- **U-08** (low). Evidence: `CryptoDashboard.Presentation/Pages/Alerts.razor:40` and `Pages/Portfolio.razor:46`
  ("This browser did not keep the change. It stays until the page is reloaded."). Issue: the message is accurate but
  reads as a warning about a change that was made. Suggestion: "The change is shown now, but this browser could not
  save it. It will be lost on reload." Polish only.

- **U-09** (low). Evidence: `CryptoDashboard.Presentation/Components/AlertWatcher.razor:125` and `:133` use
  `PriceFormatting.Price` (invariant culture, `CryptoDashboard.Application/Formatting/PriceFormatting.cs:11-19`), while
  the rest of the UI uses `DisplayFormat` in the UI culture (`CryptoDashboard.Presentation/Localization/DisplayFormat.cs:14-27`).
  Issue: in German, the notice shows "64,123.45" and the page shows "64.123,45". Suggestion: format the notice with the
  UI culture, as the page does. See also C-01.

### Accessibility

- **A-01** (medium). Evidence: the charts in `Components/Simulator/SimulatorChartCard.razor`,
  `Components/LivePrices/LiveChartCard.razor` and `Components/Economy/EconomyChartCard.razor` have no text or table
  alternative; `Pages/ForecastPage.razor:178` has a data table, which is the pattern to copy. Issue: the price, equity and
  economy charts are only readable by sight. Suggestion: add a visually hidden summary (start, end, high, low) per chart,
  and a "Show data as a table" toggle where the data is a series, as the forecast page does.

- **A-02** (medium). Evidence: `Components/AlertWatcher.razor:17` (wrapper with `role="status"` and
  `aria-live="polite"`), `:20` (inline notice with `role="alert"`), `:29` (toast with `role="alert"` and
  `aria-live="assertive"`). Issue: each alert is read out twice by a screen reader (needs verification with a
  screen reader). Suggestion: keep one live region (the toast, or the status wrapper) and remove `role="alert"` from
  the duplicate.

- **A-03** (medium). Evidence: `Pages/Alerts.razor:241-243` (portfolio alert "Delete" button has no alert name) and
  `:142-143` (price alert "Delete" has a visually hidden coin name). Issue: a list of identical "Delete" buttons
  does not tell a screen reader user which alert each button removes. Suggestion: add a visually hidden description to
  the portfolio alert button, such as the direction and the level, as the price alert button does with the ticker.

- **A-04** (low). Evidence: tables without a caption: `Pages/CoinDetail.razor:129`, `Pages/CurrencyConverter.razor:107`,
  `Pages/AiModel.razor` (its one table), `Pages/ForecastPage.razor:178`, `Pages/Regulation.razor:72`,
  `Components/Economy/EconomyCorrelationCard.razor`. The tables with captions are listed in the grep in Method. Issue:
  a table without a caption is announced without a name. Suggestion: add a `<caption class="visually-hidden">` to each.

- **A-05** (low). Evidence: `Pages/Settings.razor:88-89`, `:220-221`, `:263-264` (three "Reset to defaults" buttons
  with the same text). Issue: identical button names are not distinguishable out of context. Suggestion: add a
  visually hidden suffix ("reset coins", "reset sources", "reset theme").

- **A-06** (low). Evidence: `Pages/Regulation.razor:50` (the map SVG is `aria-hidden="true"` and its countries are
  clickable, `:52-60`), `:72` (a table of the same countries, which is the keyboard and screen reader route).
  Issue: the map cannot be operated from the keyboard, but the table covers the same information. Suggestion: keep the
  table as the documented route and say so on the page; no change required beyond that.

- **A-07** (low). Evidence: the live price tiles and the recent ticks table (`Pages/LivePrices.razor`,
  `Components/LivePrices/*.razor`) have no `aria-live` region (search found none). Issue: updates are silent for a
  screen reader, which may be the right choice for a stream that changes many times a second. Suggestion: add a
  summary live region that announces a coin's price on a user action, not on every tick. Needs verification of the
  intended behaviour.

### Functionality (missing or possible features)

- **F-01** (medium). Evidence: `Components/AlertWatcher.razor:1-2` (checks alerts while the site is open),
  `Pages/Alerts.razor:24` (says alerts "do not run when the site is closed"). The manifest exists
  (`CryptoDashboard/wwwroot/index.html:16`) but there is no service worker and no notification code (search of
  `wwwroot` and the .NET code found no `Notification` or `serviceWorker`). Issue: a price alert only works while a tab is
  open, which limits its use. Suggestion: first, ask for notification permission and show a browser notification when an
  alert fires while the page is open in the background. Second, a service worker can keep the page's state available
  offline, but it cannot run alerts when the browser is closed, which needs a server.

- **F-02** (low). Evidence: `Pages/Portfolio.razor` has XML export and import of holdings; `Pages/Alerts.razor`
  has no export (search found none). Issue: alerts cannot be backed up or moved to another browser. Suggestion: add the
  same XML export and import for alerts, reusing `HoldingsXml`'s pattern (`CryptoDashboard.Application/Portfolio/HoldingsXml.cs`).

- **F-03** (medium). Evidence: `CryptoDashboard.Domain/Simulation/StrategyOptimizer.cs:12-18` (the grid is ranked on
  the same history it is judged on; the summary says it is in-sample). Issue: the simulator shows the best of several
  thousand fitted results, which looks like evidence but is in-sample by construction. The page says so, but the
  result table has no out-of-sample check. Suggestion: add an option to fit on the first part of the period and report
  the result on the rest (walk-forward), with the two numbers shown side by side.

- **F-04** (low). Evidence: `CryptoDashboard.Infrastructure/Assistant/BrowserGeminiNano/GeminiNanoPrompt.cs:30-37` (the
  prompt describes the tool-call format; it does not state a reply language, and the UI language is not passed to it).
  Issue: the assistant may answer in English in a German or Hungarian UI. Needs verification of the model's behaviour
  in each language. Suggestion: add the UI language to the prompt, for example "Reply in {language}".

- **F-05** (low). Evidence: `Settings.razor:75` (coin checkboxes) and the README "Updating the prices" section: the
  coins are the ones embedded at build time. Issue: a user cannot add a coin without a rebuild and an updater change. Suggestion:
  document this on the Settings page, and treat adding a coin as a documented maintainer task (see G-02).

### Architecture and code design

- **C-01** (medium). Evidence: two formatters with overlapping methods: `CryptoDashboard.Application/Formatting/PriceFormatting.cs:11-19`
  (invariant culture) and `CryptoDashboard.Presentation/Localization/DisplayFormat.cs:14-27` (UI culture). Issue: a
  caller must know which one is right; the notices picked the wrong one (U-09). Suggestion: keep the invariant one for
  the assistant and inputs, and make the presentation one the only formatter for user-facing text, including the notices.

- **C-02** (medium). Evidence: `Components/AlertWatcher.razor:58` (`_ = SubscribeAsync();`) and `:104`
  (`_ = AnnounceAsync(fired, portfolioFired);`). Issue: fire-and-forget tasks swallow exceptions, so a failed save or
  subscription is silent (the save path returns a bool, but its exceptions are not observed). Suggestion: await these
  in an event handler that catches and logs, or route the task through a single helper that reports failures to the
  page's warning banner.

- **C-03** (low). Evidence: `Components/AlertWatcher.razor:41` and `:50-52`. Issue: `_coins` is built at start-up from
  every coin's history and is never read. Suggestion: remove it. Needs verification that no other code path uses it (search found
  none).

- **C-04** (medium). Evidence: `Pages/Simulator.razor` is 645 lines; the optimiser orchestration sits in the page
  (`AutoOptimizeAsync`, `:559-625`) with the run state and the form. Issue: the page mixes state, orchestration and
  display, which makes U-04 and U-05 hard to change safely. Suggestion: move the optimiser call and its result mapping
  into a small view model or an Application service, leaving the page to bind to it.

- **C-05** (medium). Evidence: `CryptoDashboard.Presentation/Services/PersonalData.cs:95` and `:100-103` (unreadable
  stored JSON becomes an empty list); `:75-84` (the next save writes the in-memory list, which replaces the stored
  value). Issue: after a corrupt or incompatible value is read, the next change overwrites it, and the user loses the
  original data without any message. Suggestion: before the first save over unreadable data, copy the raw value to a
  backup key (for example `cryptodashboard.holdings.backup`) and show a warning on the page.

- **C-06** (low). Evidence: two translation mechanisms: `CryptoDashboard.Presentation/Localization/Loc.cs:6-21`
  (resource strings for pages) and `CryptoDashboard.Application/Localization/Messages.cs` (used in five places). Issue:
  two places hold user-facing text, and they can drift apart. Suggestion: move the Application messages behind a port that
  the presentation layer implements with the same resource file.

- **C-07** (low). Evidence: `CryptoDashboard.Infrastructure/DependencyInjection.cs:46`
  (`new HttpClient()` with no timeout, no retry, no cancellation for the assistant request). Issue: a stalled endpoint
  keeps the chat waiting until the browser's own limit. Suggestion: set a timeout on the client and pass the
  chat's cancellation token through (the chat already has one, `Components/AssistantChat.razor:96`).

### Data and price history

- **D-01** (high). Evidence: the column header "Volume (USDT)" is on `Pages/Home.razor:80` and `:95`,
  `Pages/CoinDetail.razor:138` and `:146`, and `Pages/PriceHistoryPage.razor:135`. The values come from the updater:
  `CryptoUpdater/Candles/BinanceCandleSource.cs:24` (kline array, volume at index 5; Binance's kline documentation describes it as
  base-asset volume, not checked here), `CryptoUpdater/Candles/CoinbaseCandleSource.cs:32` (candle volume, base units), and
  `CryptoUpdater/Candles/YahooCandleSource.cs:74-100`. Issue: the label says USDT, but the values are a quantity of the
  coin (for example BTC), so a reader can take them as a dollar turnover. This is misleading. Needs verification of the
  Yahoo unit against the vendor's documentation. Suggestion: rename the column to "Volume (coin units)" in every place
  the label appears (also in the export header, `Application/History/PriceHistoryExport.cs`). If a dollar turnover is
  wanted, it has to come from the quote volume, which the updater does not store today.

- **D-02** (medium). Evidence: `CryptoDashboard.Domain/Prices/CandleRules.cs:7` (`MaxDailyMove = 0.5m`) and
  `CryptoUpdater/History/CandleValidator.cs:43-51` (a move above the limit throws, which stops the run for that coin).
  The README (Updating the prices) says a failure for any symbol stops the run before the commit. Issue: a genuine
  move of more than 50% in a day stops the update for that coin until someone reviews the data by hand, and the only
  signal is a failed Actions run. Suggestion: report the rejected candle in the pull request body, and allow a
  reviewed override with a named list of dates, rather than halting.

- **D-03** (medium). Evidence: the stale-data warning appears on `Pages/Home.razor:27` and `Pages/PriceHistoryPage.razor:28`
  only. The coin detail page (`Pages/CoinDetail.razor`), the simulator, the forecast and the live prices show no
  freshness. Issue: a user who lands on a coin page after the feed stopped sees no warning. Suggestion: show the same
  freshness notice in `MainLayout` or in a shared component on each page that uses the daily prices.

- **D-04** (medium). Evidence: `Pages/MarketCap.razor:174` (the circulating supply is typed in by hand, approximate values
  with no date per figure); `CryptoDashboard.Application/Prices/CirculatingSupply.cs:27-33` (`History` is empty, so no
  supply history is kept); the Disclaimer section "Circulating supply figures". Issue: market capitalisation shown
  for a day can be months old, and the page gives no date per coin. Suggestion: store an "as of" date per figure and show
  it in the table; the smallest change is a column, and the larger one is an automated source.

- **D-05** (low). Evidence: `CryptoDashboard.Infrastructure/Regulation/CryptoRegulationData.cs:13-14` (`AsOf` is set by hand,
  2026-12-01) and `Pages/Regulation.razor:23` (the date is shown). Issue: the date is shown, but nothing marks the
  snapshot as old after a set time. Suggestion: show a warning when the snapshot is older than a set number of
  months, computed from `AsOf`, the same way the price freshness check works.

### Performance

- **P-01** (medium). Evidence: `CryptoDashboard.Domain/Simulation/StrategyOptimizer.cs:25` (`YieldEvery = 100`),
  `:88-101` (each parameter set runs a full trade simulation over the period; the SMA grid covers fast periods 2-60 and
  slow periods 10-250 in steps of 5, and the RSI grid is separate). Issue: the search runs in the browser's thread and
  takes time that grows with the grid (needs measurement in the browser). Suggestion: measure the time for each coin and
  period first; if it is slow, precompute the moving averages once per period and reuse them across the grid.

- **P-02** (medium). Evidence: `Pages/LivePrices.razor:265-269` (every tick calls `ReadLatest` and `StateHasChanged`
  for the whole page); `Application/Prices/LivePriceService.cs:201`, `:263` and `:283` (the `Changed` event is raised
  on every tick); `Components/AlertWatcher.razor:54` and `:78-105` (every tick checks every armed alert). Issue: the
  page re-renders on every tick, which can be many times per second for the busy symbols (needs measurement). Suggestion:
  throttle the render to a fixed rate (for example 4 per second) and keep the state update on every tick.

- **P-03** (low). Evidence: `Pages/ForecastPage.razor:35` and `:45` (`@bind:after="Recalculate"`), with `Recalculate`
  training the ML.NET model over the last 365 days (`Infrastructure/Forecasting/MlNetPriceForecaster.cs:37`). Issue: each
  change of coin or horizon retrains the model, which may be noticeable (needs measurement). Suggestion: cache the trained
  model per coin, or run the training once per coin and reuse it for each horizon.

- **P-04** (low). Evidence: `CryptoDashboard.Infrastructure/CryptoDashboard.Infrastructure.csproj:12` (Microsoft.ML 6.0.0)
  and the embedded history of about 1.6 MB in 31 gzip files under `CryptoDashboard.Infrastructure/Data/`. Issue: all
  of it is downloaded with the WebAssembly bundle (needs measurement of the published download size). Suggestion: measure the
  published size; if the ML.NET part is large, load the forecaster on the forecast page only, which the code may already do
  (needs verification).

### Security and privacy

- **S-01** (high, latent). Evidence: `CryptoDashboard/Configuration/GeminiNanoConfiguration.cs:21` (reads `ApiKey` from
  the same configuration the browser downloads); `README.md`, "Asking the assistant" (the settings file is public
  and says to keep real keys out of it). The current `appsettings.json` has no `ApiKey` key (checked by key name). Issue:
  the design reads a secret from configuration that every visitor downloads, so an operator who follows the HTTP option
  with a real key exposes it to anyone who opens the site. The README warns, but the code cannot prevent it. Suggestion:
  the smallest change is to refuse to start with `Transport = Http` and a non-empty `ApiKey` in a published build. The
  correct option is to call the OpenAI-compatible endpoint through a server-side proxy that holds the key, so the browser never sees it.

- **S-02** (medium). Evidence: `.github/workflows/deploy.yml:41-47` and `ci.yml:25-28` write the Syncfusion key into the
  published `appsettings.json` from a secret; `CryptoDashboard/Program.cs:23-27` registers it. Issue: the key is visible
  to every visitor of the published site. This is normal for a client-side Syncfusion licence, but the terms need to be
  checked (needs verification of the Syncfusion licence terms). Suggestion: confirm the terms; if they require the key
  to stay private, serve the charts with a licence that does not need a key or move the key to a build-time
  constant with the same exposure. Do not commit the key itself.

- **S-03** (medium). Evidence: `.github/workflows/update-prices.yml:14-17` (`contents: write`, `pull-requests: write`,
  `actions: write`), `:40` (the updater code runs in the job with the token available), `:78-79` (the job merges the pull
  request). Issue: a compromised dependency in the job would have write access to the repository and the Actions
  permission. Suggestion: split the job so that the updater runs with read-only permissions and a separate job with write
  permissions only commits and merges the files it received as an artefact.

- **S-04** (medium). Evidence: `.github/workflows/update-prices.yml:78-79` (`gh pr merge --auto --squash --delete-branch
  || gh pr merge --squash --delete-branch`). Issue: if the auto-merge command fails for any reason, the second command
  merges the pull request at once, and this would skip the required checks if the branch protection does not require them
  (needs verification of the branch protection rules on `main`). Suggestion: run the direct merge only when the
  protection status says the pull request is clean, and fail otherwise.

- **S-05** (medium). Evidence: `CryptoDashboard.Presentation/Services/PersonalData.cs:16-18` (holdings and alerts in
  `localStorage`), `Components/Portfolio/HoldingEditor.razor:32-37` (free text "Institute" and "Account" labels, up to
  the length limit), `Pages/Portfolio.razor:30` (the text says the data stays in the browser). Issue: the holdings, their
  purchase dates and amounts, and the free-text account labels are stored in plain text, and there is no single control to
  delete all of them (search of `Settings.razor` and the other pages found only per-item deletes and the settings resets). Suggestion:
  add "Delete all data stored in this browser" in Settings, which clears the three keys, and say in the Disclaimer
  that the labels should not contain full account numbers.

- **S-06** (low). Evidence: `CryptoDashboard.Presentation/Components/AssistantChat.razor:125` (`exception.Message` is
  shown in the chat). Issue: an internal exception message reaches the visitor, which may include the endpoint address.
  Suggestion: show a generic message to the visitor and log the detail to the console.

- **S-07** (low). Evidence: `CryptoDashboard/wwwroot/index.html:18` and `:45` (inline scripts), no Content-Security-Policy
  (search found none). Issue: the app runs without a CSP. GitHub Pages does not let the site set response headers, so a
  CSP could only be a `<meta>` tag, and the inline scripts would need hashes. Suggestion: add a meta CSP with script hashes
  after the inline scripts are moved to files. Low risk for a static site with no user input sent to a server.

- **S-08** (low). Evidence: `CryptoDashboard/wwwroot/js/analytics.js:1-30` (loads Google Tag Manager only after the
  visitor allows it, and sets `dataLayer` before loading). Issue: the consent is a simple switch, and Google Consent Mode
  is not used (search found none; needs verification of whether the GTM container configures it). Suggestion: set the
  consent defaults to denied in the container and keep the site's own choice as the switch. The current behaviour is
  correct for the stated design; this is a refinement.

- **S-09** (low). Evidence: `CryptoDashboard.Application/Portfolio/HoldingsXml.cs:86-92` (`DtdProcessing.Prohibit`) and
  `Pages/Portfolio.razor:396` (import is limited in bytes). Issue: none found; these are the right controls. Recorded so
  that a later change does not remove them. Severity: low (note only).

### Testing and CI

- **T-01** (medium). Evidence: `CryptoDashboard.Scenarios.Tests/Features/*.feature` (10 feature files, 21 scenarios in
  the titles, listed in Method). The alert scenario covers only one alert (`PersonalData.feature:36-42`). Issue: no
  scenario covers the percentage alerts, the portfolio alerts, the live prices, the market cap page, the regulation
  page, the theme or language settings, or the price history export. Suggestion: add one scenario per page for the
  core action, starting with the percentage alert and the portfolio alert, which are the newest and least covered.

- **T-02** (medium). Evidence: no accessibility tool is referenced in `CryptoDashboard.Scenarios.Tests` (search for `axe`
  and accessibility found none). Issue: the accessibility findings above would not be caught by the tests. Suggestion:
  run an automated checker (for example axe-core) through Playwright on each page, with the known exceptions listed.

- **T-03** (medium). Evidence: `CryptoUpdater.Tests/` contains only `bin` and `obj` output (no source files, `git ls-files`
  returns nothing), and `CryptoDashboard.slnx` lists no updater test project. Issue: the updater's validation
  (`CryptoUpdater/History/CandleValidator.cs`, `CandleGapChecker.cs`, `Fred/FredSeriesUpdater.cs`) runs in the hourly job without tests.
  Suggestion: add a test project with the validator and gap rules, add it to the solution, and add it to the test loop in
  `update-prices.yml:58-61`.

- **T-04** (medium). Evidence: `.github/workflows/update-prices.yml:55-61` (the update's pull request is tested with the
  unit tests only, and the browser scenarios are left out on purpose); `:83-85` (the deploy is started by hand after the
  merge); `.github/workflows/deploy.yml:23` (manual runs deploy without a CI run on the merged commit). Issue: the price
  data that reaches the live site has not been through the browser scenarios or the CI workflow. Suggestion: run the
  scenario project on the price branch before the merge, or have the deploy job wait for a CI run on the new commit.

- **T-05** (medium). Evidence: `CryptoDashboard.Presentation.Tests` (43 test methods) does not reference bUnit (search of the
  project file found none). Issue: the Blazor components with logic (the alert forms, the holding editor, the simulator
  validation) are tested only through the browser. Suggestion: add bUnit tests for the forms and for the alert and
  portfolio state changes.

- **T-06** (low). Evidence: `.github/workflows/ci.yml:51-59` (the embedded-data check uses six hard-coded symbols and
  greps the wasm for the file names only). Issue: a new coin, or a file that is present but empty, passes the check.
  Suggestion: read the list from the `Data` folder and check that each file is non-empty and parses.

- **T-07** (low). Evidence: `.github/workflows/update-prices.yml:27` and `:32` (`checkout@v5`, `setup-dotnet@v5`) and
  `.github/workflows/ci.yml:16` and `:19` (`checkout@v7`, `setup-dotnet@v6`). Issue: the two groups of workflows use
  different action versions, and actions are pinned by major version only. Suggestion: align the versions, and pin by
  commit SHA; Dependabot already watches the GitHub Actions ecosystem (`.github/dependabot.yml`).

- **T-08** (low). Evidence: `.github/workflows/ci.yml:36-37` (`-warnaserror`) is good; no analyzer, `.editorconfig` or
  coverage step appears in the workflows (search). Issue: style and coverage are not checked. Suggestion: add
  `dotnet format --verify-no-changes` and a coverage report as an informational step.

### Documentation

- **G-01** (medium). Evidence: `README.md` has an "Analytics" section (line 143) but no section on the data kept in the
  browser (holdings, alerts and settings). The Portfolio and Alerts pages explain it (`Pages/Portfolio.razor:30`,
  `Pages/Alerts.razor:21`). Issue: the README does not state what is stored locally or how to remove it. Suggestion:
  add a "Data kept in this browser" section that lists the four `localStorage` keys and the reset path (see S-05).

- **G-02** (low). Evidence: `README.md` has no prerequisites section; "Local development" (line 130) is one command.
  Issue: the required .NET SDK (`global.json`, 11.0.100), the Chromium install and the Chromium install are described in
  different sections. Suggestion: add a short "Prerequisites" list at the top of "Local development".

- **G-03** (low). Evidence: `README.md` "Asking the assistant" (around lines 95-112) says the model is downloaded "from a
  button on the panel", while the download button is on the AI model page (`Pages/AiModel.razor`), and the chat panel has no
  download control (search of `AssistantChat.razor`). Issue: the instruction points to the wrong page. Suggestion: correct the sentence.

- **G-04** (low). Evidence: the price alert limitation (alerts only run while the site is open) is stated on the Alerts page
  (`Pages/Alerts.razor:24`) but not in the README. Issue: a maintainer reading the README would not know this. Suggestion:
  add one sentence to the README.

- **G-05** (low). Evidence: `Pages/Disclaimer.razor:17-49` covers data, economy, supply, forecast, assistant and analytics.
  The optimiser's in-sample limitation is explained on the Simulator page and the Home page (`Pages/Home.razor:170`), but
  not in the Disclaimer. Issue: the Disclaimer is where a reader looks for the limits of each tool. Suggestion: add a short
  paragraph on the optimiser and the trigger viewer, in line with the existing wording.

## Prioritised next steps

1. **D-01** Rename the Volume column to coin units, or store quote volume (high; misleading label on every price table).
2. **S-01** Stop the HTTP transport from shipping an API key to the browser, or route it through a proxy (high, latent).
3. **U-02** Name the quote currency of the selected feed in alerts and notices, and fix the "USD" text (medium; wrong unit in alert messages).
4. **C-05** Back up unreadable local data before the next save, and warn the user (medium; silent data loss).
5. **F-01** Add browser notifications for alerts that fire while the page is open in the background (medium; alerts are easy to miss).
6. **T-03** Add tests for the updater's validation and wire them into CI and the hourly job (medium; the job that writes the data has no tests).
7. **T-04** Run the browser scenarios on the price pull request, or wait for CI on the merged commit before deploying (medium).
8. **A-02** and **A-03** Remove duplicate live announcements and name the portfolio alert delete buttons (medium; screen reader users).
9. **A-01** Add a text summary or data table for each chart (medium; charts are unreadable without sight).
10. **S-05** Add a "delete all data stored in this browser" control, and document the stored keys (medium; no single control for personal data).
