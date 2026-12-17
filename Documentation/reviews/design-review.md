# CryptoDashboard design review

Reviewed revision: `main` at commit `202cccf` (worktree `CryptoDashboard-main`). Review date: 2026-12-07.

Status update: 2026-12-17, after PR #241 (merge commit `3ec4959`). The findings below keep their original text and evidence line numbers, which refer to the 2026-12-07 revision. Each finding that PR #241 changed has a `Status` line.

## Summary

CryptoDashboard is a well-structured Blazor WebAssembly app. The layering is clean: the Domain has no dependencies, the Application depends only on the Domain, the Infrastructure and Presentation projects depend only on the layers inside them, and the host is the only composition root. The financial pages carry disclaimers, the XML import is hardened against DTD and entity attacks, the localization is tested against the English keys, and the navigation and the error boundary are handled with care.

The main risks are on the user side and in the operations side. The two most important user-facing problems are on the Home page, where strategy "buy" and "sell" trigger prices with a Copy button sit above the not-advice caveat, which is in small print, and in the Simulator, where the parameters are called "optimal" although they were fitted in-sample on the full history. On the operations side, the hourly price updater stops on any daily move above 50% until a developer edits code, and the update pull request probably never receives CI checks; that last point depends on repository settings this review could not read. Security hardening is improving: the host page now has a Content Security Policy (S-01, partly fixed), but the optional HTTP assistant transport still puts an API key in client-side configuration.

Findings by severity (72 in total; A-02, A-03 and T-02 are fixed, and U-01, U-02, U-03, D-06, P-02 and S-01 are partly fixed. 69 remain open, counting the partly fixed ones):

- high: 2 (both partly fixed)
- medium: 22
- low: 45

## Method and scope

What was read:

- The root `README.md` in full.
- The composition root `CryptoDashboard/Program.cs`, the host files in `CryptoDashboard/wwwroot/` (`index.html`, `appsettings.json`, `staticwebapp.config.json`, `js/analytics.js`), and `CryptoDashboard.Server/Program.cs`.
- The layout and the menu (`Layout/MainLayout.razor`, `Components/MainMenu.razor`), the Disclaimer, Home, Simulator and Settings pages, the Simulator and assistant components, and the page text of many other Razor pages, mostly through targeted searches rather than full reads.
- The Domain simulation code (`Domain/Simulation/*.cs`, including `OptimalDefaults.cs` and `StrategyOptimizer.cs`), the Application assistant and its ports, the Infrastructure adapters for the assistant, the live feeds and the embedded data, and the Presentation services for storage (`PersonalData.cs`, `SettingsStore.cs`, `AnalyticsConsent.cs`).
- The updater entry point and the validator (`CryptoUpdater/Program.cs`, `History/CandleValidator.cs`).
- All five workflows in `.github/workflows/`.
- The browser feature files in `CryptoDashboard.Scenarios.Tests/Features/`, the step files, and the package references of the test projects.
- The Presentation resource files (`Resources/*.resx`) and the project references of every project.

How the claims were checked: by reading the cited lines, by `grep` counts across the Razor and C# files, and by `git grep` and `git log` on the committed tree. Test counts are approximate, taken from attribute occurrences.

What was not run:

- No build, no unit test, no browser scenario and no run of the app. Claims about runtime behaviour (performance, focus handling, screen-reader output, auto-merge behaviour) are marked `needs verification` where they depend on running the app or on repository settings that are not in the repository.
- No GitHub settings were read (branch protection, required checks, Pages source).
- The Syncfusion license key was not read; the repository copy of `Syncfusion:LicenseKey` is empty.
- The price data was not analysed beyond its size and file list.

Environment notes: git reported `garbage found` warnings for the shared object store while the review ran. The review wrote two short-lived temporary files under the user profile to compare resource key lists, and removed them. Nothing in the source, the price data or the git state was changed. The file `Documentation/reviews/design-review.md` already existed in this worktree as a tracked file from an earlier review (commit `b786902`, based on `d8cf2bd`); this review replaces its content. The earlier version remains in git history.

## Findings

Severity: `high` is broken or misleading for users, or a correctness or safety risk; `medium` is clear friction or gap; `low` is polish.

### Usability

- **U-01** (partly fixed)
  - **Severity**: high
  - **Status**: partly fixed. The explanation now sits above the trigger table, at body text size (PR #241). Open: the Copy label and the fit period in the column header.
  - **Evidence**: `CryptoDashboard.Presentation/Pages/Home.razor:131-146` (sell trigger with a Copy button), `Home.razor:160-161` (the explanation, in a `chart-hint` paragraph below the table), `Home.razor:165-167` (trading signals section).
  - **Issue**: The home page shows exact buy and sell trigger prices, each with a Copy button, for strategies whose parameters were fitted to the full history. The sentence that they are not a forecast and not orders sits in small print below the table, after the actionable values.
  - **Suggestion**: Smallest change: move the explanation above the table, at normal text size, and say that the levels come from past prices. Next: label the Copy action "Copy level" and put the fit period in the column header. Larger: show each trigger next to its out-of-sample result (see F-01).

- **U-02** (partly fixed)
  - **Severity**: high
  - **Status**: partly fixed. The label is now "best-fit" in all six languages (PR #241). Open: the fitted date range next to the button, and the out-of-sample split (F-01).
  - **Evidence**: `CryptoDashboard.Domain/Simulation/OptimalDefaults.cs:9-17` (the parameters are called optimal and were fitted to the full history; the comment says they describe what would have worked in that history, not what will work next), `CryptoDashboard.Presentation/Pages/Simulator.razor:54` (the alert "Restore optimal values"), `Simulator.razor:135` (comment), `Simulator.razor:308` (`ApplyOptimalDefaults`).
  - **Issue**: The word "optimal" tells a user that the parameters are the best choice. They are the best choice for the past data only, with no out-of-sample test. The caveat is in a code comment, and the UI label does not carry it.
  - **Suggestion**: Change the UI label to something like "Best fit to past prices" in all six languages, and show the fitted date range next to the button. Next: see F-01 for an out-of-sample split.

- **U-03** (partly fixed)
  - **Severity**: medium
  - **Status**: partly fixed. The text filter at the top of the menu is in place and takes the focus when it opens (PR #241). Open: the list of recently opened pages.
  - **Evidence**: `CryptoDashboard.Presentation/Components/MainMenu.razor:50-137` (eleven groups and about 55 links).
  - **Issue**: The menu is the only navigation, and it has no search, filter or list of recently opened pages. Finding a page depends on knowing which group it is in.
  - **Suggestion**: Smallest: a text filter at the top of the panel that matches the labels, client side and with no new data. Next: a short list of recently opened pages in local storage.

- **U-04**
  - **Severity**: low
  - **Evidence**: `Pages/Commodities.razor:90` ("not investment advice"), `Pages/MortgageRates.razor:152` ("not financial advice"), `Pages/EthereumNetwork.razor:109`, `Pages/ForecastPage.razor:211`, `Pages/RiskFreeRates.razor:80`, `Pages/CryptoTax.razor:17` (a "first draft" banner), `Pages/Disclaimer.razor:19`.
  - **Issue**: About 30 pages carry their own disclaimer with different wording ("investment advice", "financial advice", "not a forecast") and different placement (some at the top, most at the bottom in small text). The meaning is largely the same, but the reader sees no standard.
  - **Suggestion**: One shared `DisclaimerNote` component with a standard sentence for each kind (not advice, snapshot, historical), placed at the top of each page. The translations are then maintained once.

- **U-05**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Presentation/Components/AlertWatcher.razor:1-2` (the watcher works while the site is open), `AlertWatcher.razor:29` (in-app toast container). The alerts page (`Pages/Alerts.razor`) was checked by search and contains no such statement.
  - **Issue**: A price alert fires only while the site is open in a tab, and it appears as a toast. The alerts page does not say so, so a user may expect a notification when the tab is closed.
  - **Suggestion**: Add one visible sentence on the alerts page stating that alerts are checked while the site is open. The notifications change is in F-03.

- **U-06**
  - **Severity**: low
  - **Evidence**: `Pages/Home.razor:160` ("the RSI strategy with the stored fitted parameters"), `Home.razor:165` ("the latest buy or sell signal of each known strategy").
  - **Issue**: Technical terms (RSI, strategy, fitted parameters) appear in the main text of the home page. Most visitors will not know them.
  - **Suggestion**: Keep the terms, but put one plain sentence before them, for example: "A relative strength index (RSI) rule buys when a price has fallen a lot and sells when it has risen a lot."

- **U-07**
  - **Severity**: low
  - **Evidence**: `Pages/AiModel.razor` (the only page found by search with a `<table>` and no `table-responsive` wrapper; the other tables use one).
  - **Issue**: A wide table on a narrow screen can force horizontal scrolling of the whole page. Verified only by the absence of the wrapper; the width was not measured. Needs verification on a narrow viewport.
  - **Suggestion**: Wrap the table in the same `table-responsive` div the other tables use.

- **U-08**
  - **Severity**: low
  - **Evidence**: 43 occurrences of a hard-coded `$` before a value in 12 Razor files, for example `Pages/Home.razor`, `Pages/CoinDetail.razor`, `Pages/MarketCap.razor`, `Pages/PriceHistoryPage.razor`, `Pages/StockMarket.razor` (found by search). The chosen currency is held in `Services/CurrencyStore.cs` and used by the converter and the portfolio.
  - **Issue**: Coin prices always show `$`, while the converter and the portfolio let the visitor choose a currency. It is not clear whether coin prices are meant to stay in US dollars. Needs verification of the intended behaviour.
  - **Suggestion**: State on the price pages that the prices are in US dollars, or convert them with the selected rate.

- **U-09**
  - **Severity**: low
  - **Evidence**: `Pages/Disclaimer.razor:37` ("capitalization"), `Disclaimer.razor:42` ("capitalisation"), `Disclaimer.razor:47` ("licences").
  - **Issue**: British and American spellings are mixed on the same page.
  - **Suggestion**: Choose one spelling for the English text and apply it to every resource file.

- **U-10**
  - **Severity**: low
  - **Evidence**: `Components/MainMenu.razor:113` ("Staking yields and Treasury yields" under Economy), `MainMenu.razor:120` ("Säule 3a accounts") against the page name "Pillar 3a" (`Pages/Pillar3a.razor`).
  - **Issue**: Some menu labels do not match the page titles, and one label joins two topics.
  - **Suggestion**: Use the page title as the menu label, and split the staking and Treasury entries.

### Accessibility

- **A-01**
  - **Severity**: low
  - **Evidence**: `Components/MainMenu.razor:141` (`Toggle` only flips the flag), `MainMenu.razor:146-153` (closes on navigation), `MainMenu.razor:155-163` (Escape returns focus to the toggle).
  - **Issue**: The open menu panel is a `nav` with no dialog role, no `aria-modal` and no focus movement when it opens. The backdrop is not focusable, so Tab can leave the panel into the page behind it. The Escape handling is good. Needs verification with a screen reader.
  - **Suggestion**: Move focus to the first link when the panel opens, and keep focus inside the panel until it closes.

- **A-02** (fixed)
  - **Severity**: medium
  - **Status**: fixed. The simulator inputs set `aria-invalid` and `aria-describedby`, and the message element has the matching id (`SimulatorFields`, `SimulatorFieldError`).
  - **Evidence**: `Components/Simulator/SimulatorControlPanel.razor:29-30` (input and field error), `Components/Simulator/SimulatorFieldError.razor:5` (the error is a `div` with class `invalid-feedback`). `aria-invalid` and `aria-describedby` appear only twice in the Presentation markup (found by search), and the simulator inputs use neither.
  - **Issue**: A screen reader user is not told that an input is invalid, and the message is not linked to its input.
  - **Suggestion**: Add `aria-invalid="true"` and `aria-describedby` pointing at the message id when `Errors` contains the field. Use the same pattern on every form.

- **A-03** (fixed)
  - **Severity**: medium
  - **Status**: fixed. The holders tabs handle the arrow keys, Home and End, and only the selected tab is in the tab order (PR #241). The two pages still have separate handlers, and no test covers this yet.
  - **Evidence**: `Pages/Holders.razor:19-28` (a `tablist` with two `tab` buttons and no key handler). `Pages/Settings.razor:457-458` implements arrow-key navigation for its tabs.
  - **Issue**: The holders tabs do not follow the WAI-ARIA tab pattern: the arrow keys do nothing, so keyboard users must Tab through each tab. The settings page has the behaviour, so the two pages differ.
  - **Suggestion**: Move the key handler from the settings page into a small shared component and use it in both places.

- **A-04**
  - **Severity**: medium
  - **Evidence**: `Components/LivePrices/LiveChartCard.razor:33`, `Components/Economy/EconomyChartCard.razor:82`, `Components/Simulator/SimulatorChartCard.razor:30` (three of the ten files that render `SfChart`). The simulator also has a table (`Components/Simulator/SimulatorCompareTable.razor`); no comparable text alternative was found for the economy and live charts.
  - **Issue**: The charts are drawn by Syncfusion. Whether a screen reader announces them meaningfully needs verification.
  - **Suggestion**: Add a "Show as table" toggle to each chart card that renders the same series, following the table pattern of the simulator.

- **A-05**
  - **Severity**: low
  - **Evidence**: `Pages/PaperMoney.razor:170-171` (two external links with `target="_blank"` and no notice), `Pages/PaymentCosts.razor:155-156` and the other external links in that file (nine links with `target="_blank"`). Each has a `rel` attribute, but no "(opens in a new tab)" text, which the Disclaimer page provides at `Pages/Disclaimer.razor:87`.
  - **Issue**: Links that open a new tab are not announced as such.
  - **Suggestion**: Add the same visually hidden text used on the Disclaimer page.

- **A-06**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard/wwwroot/css/app.css` has `prefers-reduced-motion` rules (lines 1301, 1746, 2197) and about 20 focus rules, but no `forced-colors` rule.
  - **Issue**: Windows high-contrast users get no adjustment for the custom cards, badges and chart colours.
  - **Suggestion**: Add a `@media (forced-colors: active)` block for the cards, the badges and the focus outline.

- **A-07**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard/wwwroot/css/app.css:2018` (`[data-theme="dark"]`) and `app.css:2063` (`[data-theme="terminal"]`).
  - **Issue**: The dark and terminal themes were not checked for text contrast. Needs verification of the badge colours (Safe, Deprecated, Broken) and the chart labels.
  - **Suggestion**: Run an automated contrast check on each theme and fix the pairs that fail.

### Functionality (missing or possible features)

- **F-01**
  - **Severity**: medium
  - **Evidence**: `CryptoDashboard.Domain/Simulation/StrategyOptimizer.cs:79-100` (the search runs over one range), `OptimalDefaults.cs:9-17` (the optimum is over the full history), `Components/Simulator/SimulatorControlPanel.razor:29-44` (the form fields seen; none is a split date).
  - **Issue**: The trade simulator and its optimizer have no out-of-sample evaluation, so the best parameters always look good in the period they were chosen on.
  - **Suggestion**: Smallest: let the optimizer search on the first part of the period and show the result on the last part as a second line in the results table. Next: a walk-forward option.

- **F-02**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Domain/Simulation/TradeSimulator.cs` (the cost is a fee rate only), `CryptoDashboard.Domain/Simulation/SimulationMetrics.cs:11-15` (time in market, annualised return and trade counts; no Sharpe ratio). Drawdown is shown in `Components/Simulator/SimulatorSummaryCards.razor`.
  - **Issue**: A backtest without slippage or taxes overstates the result, and the page does not say which costs are left out.
  - **Suggestion**: Say in the simulator introduction which costs are not modelled. Next: an optional slippage percentage in the form and in `TradeSimulator`.

- **F-03**
  - **Severity**: medium
  - **Evidence**: `Components/AlertWatcher.razor:29` (in-app toast). A search of the code found no use of the browser Notification API.
  - **Issue**: Price alerts cannot reach the visitor when the site is not open, which is the usual case for an alert.
  - **Suggestion**: Add an opt-in button that asks for notification permission and calls the Notification API when an alert fires while the site is open. Email or push would need a server, which the site does not have.

- **F-04**
  - **Severity**: low
  - **Evidence**: `Pages/Disclaimer.razor:52` (the page says it "does not show how accurate the model has been in the past"); `Pages/ForecastPage.razor:211`.
  - **Issue**: The forecast could be checked against the last 30 days of known closes, but the page does not offer this.
  - **Suggestion**: Add a backtest over the last 30 days for the selected horizon, with the mean error, and show it on the page.

- **F-05**
  - **Severity**: medium
  - **Evidence**: `Pages/PriceHistoryPage.razor:94-95` (CSV and Excel export), the simulator trade export (`CryptoDashboard.Application.Tests/SimulatedTradesExportTests.cs`), and the portfolio XML export. A search found no export control on the other data pages, for example the stock market, derivatives, economy and holders pages.
  - **Issue**: Users who want the data behind a table have to copy it by hand from most pages.
  - **Suggestion**: A shared export button that writes the rows of any table to CSV, reusing the existing export code.

- **F-06**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard/wwwroot/manifest.json` exists; `git grep serviceWorker` finds no reference in the tracked files.
  - **Issue**: The site can be installed as a home-screen app, but it does not work offline, although the price and economy data is embedded in the application and could be cached.
  - **Suggestion**: Add a service worker that caches the published files. Check how it interacts with the Blazor update mechanism first.

- **F-07**
  - **Severity**: low
  - **Evidence**: `README.md:279` ("Not built: the token unlock schedules").
  - **Issue**: A known gap that the README documents. Listed for completeness.
  - **Suggestion**: Keep the note, and decide whether another free source is acceptable.

- **F-08**
  - **Severity**: low
  - **Evidence**: `Components/AssistantChat.razor:20-26` (the "Price assistant unavailable" notice with a link to the AI model page).
  - **Issue**: The assistant is unavailable in browsers without the built-in AI, and the only fallback is the notice. The same data is in the tables, but the notice does not point to them.
  - **Suggestion**: Link the notice to the data tables for the common questions, such as the latest price and the price change.

### Architecture and code design

- **D-01**
  - **Severity**: medium
  - **Evidence**: `CryptoDashboard.Presentation/Pages/Simulator.razor` (690 lines), `Pages/Settings.razor` (667), `Pages/Portfolio.razor` (633), `Pages/Alerts.razor` (443), `Pages/CurrencyConverter.razor` (433). Commits `9f7c0ef` and `4841548` show that extraction of components is in progress.
  - **Issue**: Several pages still hold markup, state and calculations in one file, which makes them hard to test and to change.
  - **Suggestion**: Continue the extraction. Move the calculations into Application use cases, so that each page keeps only its state and layout.

- **D-02**
  - **Severity**: medium
  - **Evidence**: `CryptoDashboard.Presentation/Services/StockExchangeCatalog.cs` (a snapshot dataset, which `README.md:277` says is maintained by hand), `Services/PaperMoneyCatalog.cs`, `Services/PortfolioValue.cs`.
  - **Issue**: Data and calculations sit in the Presentation layer, which the README describes as the UI layer. The catalogs cannot be reused or tested without the UI.
  - **Suggestion**: Move the catalogs to the Domain or the Infrastructure data layer, and keep only the formatting in Presentation.

- **D-03**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Presentation/Services/TestIds.cs` (330 lines) and about 294 `data-testid` attributes in the Razor files.
  - **Issue**: Test identifiers are part of the production markup. They are harmless, but they add noise to every page.
  - **Suggestion**: Keep them, and document the convention in the README so that new pages follow it.

- **D-04**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard/wwwroot/index.html:49-78` (six languages of the loading and error texts, typed by hand in a script).
  - **Issue**: These texts are translated outside the resource system. A change of wording needs an edit in two places.
  - **Suggestion**: Generate the script block from the resource files at build time. As a smaller step, add a comment that names the resource source.

- **D-05**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Domain/Simulation/StrategyOptimizer.cs:79-100` (no `CancellationToken`), `Pages/Simulator.razor:630-646` (the optimizer call and the progress callback).
  - **Issue**: The optimizer runs for up to about 35 seconds in the browser (`OptimalDefaults.cs:14-16`) and cannot be cancelled. A busy flag prevents a second run, but the user cannot stop the first.
  - **Suggestion**: Add a `CancellationToken` parameter and a cancel button next to the progress bar.

- **D-06** (partly fixed)
  - **Severity**: medium
  - **Status**: partly fixed. Unreadable data was already copied to a `.backup` key before any save. PR #241 adds a notice on every page when a stored list could not be read in full (`StoredDataNotice`). Open: the version field in the stored document, and an in-app restore.
  - **Evidence**: `CryptoDashboard.Presentation/Services/PersonalData.cs:95-103` (stored data that cannot be read is treated as an empty list, with the comment "the next change replaces it"), `PersonalData.cs:60-75` (holdings and alerts are saved as a whole).
  - **Issue**: If the stored JSON is damaged, the visitor sees an empty portfolio, and the next save overwrites the damaged value, so the holdings cannot be recovered from the browser. The damage can also come from a change of the stored model.
  - **Suggestion**: Keep the damaged value under a second key before the first save, and show a notice that the stored data could not be read. Then add a version field to the stored document.

- **D-07**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Presentation/Services/SettingsStore.cs:27` (the stored settings are deserialized with no version check). Needs verification of whether an older format is ever read.
  - **Issue**: The stored documents have no version field, so a change in the model can silently drop values.
  - **Suggestion**: Add a version property to each stored document, starting at 1.

- **D-08**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Infrastructure/Assistant/BrowserGeminiNano/GeminiNanoPrompt.cs:22` and `:98` (tool results are cut to 1,500 characters), `CryptoDashboard.Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs:49` (no cut on the HTTP path), `CryptoDashboard.Application/Assistant/AssistantService.cs:75-80` (an exception message is returned to the model as text).
  - **Issue**: The size limit exists only in the browser adapter, so the HTTP transport sends unbounded tool results. Exception text is passed into the conversation.
  - **Suggestion**: Move the size limit into `AssistantService`, so that it applies to both transports, and return a generic message to the model while logging the detail.

- **D-09**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Presentation/Pages/Home.razor:256-265` (the page calls the trading-signal functions in the Domain and fits the result to the view), `Pages/Simulator.razor:517` (date parsing in the page).
  - **Issue**: Small pieces of logic sit in pages, where they cannot be unit tested without the UI.
  - **Suggestion**: Move the calls into Application services with tests, and keep the page as a view.

### Data and price history

- **P-01**
  - **Severity**: medium
  - **Evidence**: `CryptoUpdater/History/CandleValidator.cs:16` (the confirmed-move list), `CandleValidator.cs:26` (an example entry), `README.md:108-111` (the rule and the instruction to add a day only after a hand check), `CryptoUpdater/History/SymbolHistoryUpdater.cs:30`.
  - **Issue**: Any daily move above 50% stops the hourly run with an error until a developer edits the code list. There is no documented override for an operator, so the price update stays stopped until someone changes the code.
  - **Suggestion**: Document the recovery steps in the README: who checks the move, how to add it, and how to confirm the run. Next: a reviewed override file in the repository, changed through a pull request, that the validator reads.

- **P-02** (partly fixed)
  - **Severity**: medium
  - **Status**: partly fixed. The catalogs that state an `AsOf` date show a warning when it is more than 180 days old (PR #241). The stock exchange snapshot of 31 May 2026 shows it now. This is a runtime notice, not the unit test the suggestion describes, so CI does not fail when a catalog ages. Open: the rate calendar and the optimal parameters, which have no date to check.
  - **Evidence**: `CryptoDashboard.Application/Prices/CirculatingSupply.cs:60` (a freshness check with `MaxAgeDays`), `README.md:136-138` (the rate decision calendar, updated by hand), `README.md:277` (the stock exchange snapshot, "end of May 2026"), `Domain/Simulation/OptimalDefaults.cs:14-16` (the optima "must be recalculated").
  - **Issue**: Only the circulating supply has an age check. The rate calendar, the stock exchange snapshot, the optimal parameters and the regulation and algorithm catalogs are hand-maintained with no check that fails when they become old. Needs verification for the catalogs.
  - **Suggestion**: Add a unit test per hand-maintained dataset that fails when its `AsOf` date is older than an agreed number of months, following the pattern of `CirculatingSupply`.

- **P-03**
  - **Severity**: medium
  - **Evidence**: `CryptoDashboard.Domain/Simulation/OptimalDefaults.cs:14-16` ("no test checks this yet: a full grid search takes about 35 seconds").
  - **Issue**: The stored optimal parameters are not checked against the embedded history, so when the history changes the parameters can silently stop matching it. The comment says no test checks this; `CryptoDashboard.Domain.Tests/OptimalDefaultsTests.cs` was not read in full, so this needs verification.
  - **Suggestion**: Add a scheduled check, or a test on a small subset of coins, that recomputes the optimum and compares it to the stored value.

- **P-04**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Application/Prices/CirculatingSupply.cs` (hand-typed supply figures with `AsOf`), `CryptoDashboard.Infrastructure/Supply/EmbeddedCoinSupply.cs` (CoinGecko supply figures), `README.md:231` (the supply page), `CryptoDashboard.Presentation/Pages/Disclaimer.razor:42`. Needs verification of whether the two sets of figures differ.
  - **Issue**: Two supply sources exist for the same coins: one typed by hand for the market capitalisation page and one from CoinGecko for the supply page. They can disagree, and the pages do not say how they relate.
  - **Suggestion**: Use one source for both pages, or state on each page which figure is used and why.

- **P-05**
  - **Severity**: low
  - **Evidence**: `README.md:24-30` (Yahoo Finance, Binance, Coinbase, blockchain.info, FRED, DefiLlama, Deribit, OKX, StockAnalysis and others), `Pages/Disclaimer.razor:24` ("subject to the terms of use of the selected source").
  - **Issue**: The site relies on many third-party sources, several of them unofficial endpoints, and their terms of use are not listed in one place. Needs verification of each source's current terms.
  - **Suggestion**: Add a table of sources with their terms link, licence and attribution requirement, and review it at each release.

- **P-06**
  - **Severity**: medium
  - **Evidence**: `CryptoUpdater/Program.cs:140-145` and `:183-185` (30-second timeouts), `CryptoUpdater/Candles/CoinbaseCandleSource.cs:60` and `CryptoUpdater/UpdateRunner.cs:78` (fixed delays between requests). No retry or backoff was found in the updater.
  - **Issue**: A single transient error from a source fails that symbol for the hour, and the next run retries only after an hour.
  - **Suggestion**: Add a retry with exponential backoff for each HTTP call (three attempts is typical), and log each retry. The .NET standard resilience handler can be used.

### Performance

- **PF-01**
  - **Severity**: medium
  - **Evidence**: `CryptoDashboard.Infrastructure/CryptoDashboard.Infrastructure.csproj:23-39` (`EmbeddedResource` for each data folder), `CryptoDashboard.Infrastructure/Data` (126 `.txt.gz` files, about 5.0 MB), `CryptoDashboard.Infrastructure/Common/EmbeddedTable.cs:20` (the data is read from the assembly).
  - **Issue**: All the data is compiled into the WebAssembly assembly, so every visitor downloads all of it on the first visit, including visitors who open one page. Every data update also needs a full rebuild and redeploy of the app.
  - **Suggestion**: Smallest change: keep the same files, but serve them from `wwwroot` and load each feed on demand with `HttpClient`. The CI check that greps the WebAssembly file for the symbol files (`.github/workflows/ci.yml`) would then check the published folder instead. Measure the download size before and after.

- **PF-02**
  - **Severity**: medium
  - **Evidence**: `Pages/Home.razor:256-265` (trading signals for all coins on load), `Pages/CorrelationMatrix.razor` and `Pages/RainbowChart.razor` (computed in the browser, as `README.md:270-275` says).
  - **Issue**: These calculations run on the UI thread when the page opens. The cost was not measured, so the effect on a slow device is unknown. Needs verification.
  - **Suggestion**: Measure the time on a mid-range device. If it is above about 100 ms, move the calculation to a Web Worker or precompute it in the updater.

- **PF-03**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Infrastructure/Forecasting/MlNetPriceForecaster.cs` (318 lines; trains in the browser, per `README.md:181-183`).
  - **Issue**: Training a model on the UI thread can freeze the page for the length of the training. Needs verification of the time taken.
  - **Suggestion**: Measure the training time, and show a busy state. Consider training once and caching the coefficients.

- **PF-04**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard/wwwroot/index.html:48` (the Syncfusion chart script is loaded before the app, on every page).
  - **Issue**: The chart library is loaded on pages without charts. Its size and cost were not measured. Needs verification.
  - **Suggestion**: Load the chart script on the first page that needs it.

- **PF-05**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Domain/Simulation/OptimalDefaults.cs:14-16` (about 35 seconds for a full grid search).
  - **Issue**: The optimizer runs in the browser for each coin and period the user picks, and the default is the full grid. Cancellation is covered by D-05.
  - **Suggestion**: Offer a coarser grid as the default, and keep the full grid behind an explicit choice.

### Security and privacy

- **S-01** (partly fixed)
  - **Severity**: medium
  - **Status**: partly fixed. The host page sets a Content Security Policy. Inline scripts are allowed by hash, and the import map hash is added after publish (PR #241). The Google Tag Manager host is allowed in the policy, and it still loads only after consent. Open: the header for the Azure deployment in `staticwebapp.config.json`, and a narrower `connect-src` than `https:`.
  - **Evidence**: `CryptoDashboard/wwwroot/staticwebapp.config.json` (only `X-Content-Type-Options: nosniff` in `globalHeaders`), `CryptoDashboard/wwwroot/index.html` (no CSP `meta` element; inline scripts at lines 18-26 and 49-78), `CryptoDashboard/wwwroot/js/analytics.js:17` (loads a script from `googletagmanager.com`).
  - **Issue**: There is no Content Security Policy, so any script injected into the page would run without restriction. GitHub Pages cannot set response headers, so a `meta` element is the only option there.
  - **Suggestion**: Add a `meta http-equiv="Content-Security-Policy"` with a hash for each inline script, and allow `googletagmanager.com` only after consent. Add the header in `staticwebapp.config.json` for the Azure deployment.

- **S-02**
  - **Severity**: medium
  - **Evidence**: `CryptoDashboard.Infrastructure/Assistant/GeminiNanoSettings.cs:33` (the `ApiKey` setting), `CryptoDashboard.Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs:34-36` (the key is sent as a bearer token from the browser). The shipped `appsettings.json` has no key, but `README.md:168-172` says the file is public.
  - **Issue**: The HTTP transport runs in the browser, so any key set in configuration is delivered to every visitor. The README warns about this, but the code does not prevent it.
  - **Suggestion**: Document the HTTP transport as development-only. Next: a small server-side proxy that holds the key and is the only endpoint the browser calls.

- **S-03**
  - **Severity**: medium
  - **Evidence**: `CryptoDashboard.Presentation/Services/PersonalData.cs:10-11` (holdings and alerts are kept in local storage), `Presentation/Pages/Disclaimer.razor:60-63` (the analytics section is the only storage described), `CryptoDashboard.Infrastructure/Prices/Binance/BinanceRealtimeFeed.cs:9` (the live feeds are opened from the visitor's browser).
  - **Issue**: The Disclaimer describes the analytics choice but not the holdings and alerts kept in the browser, nor the direct connections of the browser to third-party live feeds, which show the visitor's address to those services.
  - **Suggestion**: Add a short privacy section to the Disclaimer page: what is stored in local storage, that nothing is sent to the site's server, and that the live feeds are opened by the browser.

- **S-04**
  - **Severity**: low
  - **Evidence**: `.github/workflows/ci.yml:24-31` and `.github/workflows/deploy.yml:40-47` (the Syncfusion key is written from a secret into the published `appsettings.json`), `CryptoDashboard/wwwroot/appsettings.json` (the repository copy is empty).
  - **Issue**: The key is delivered to browsers by design, so it is not a secret in the strict sense. The repository copy is correctly empty. Documenting this avoids a future mistake.
  - **Suggestion**: Add one README sentence that the key is visible to visitors and must be a Syncfusion key that suits a public site. Do not copy the key into any file.

- **S-05**
  - **Severity**: low
  - **Evidence**: `.github/workflows/ci.yml:16` (`actions/checkout@v7`), and the same tag pattern in every workflow. `.github/dependabot.yml` covers the github-actions ecosystem.
  - **Issue**: Actions are pinned to tags, not to commit SHAs, so a moved tag would change the code that runs with the repository's permissions.
  - **Suggestion**: Pin each action to a full commit SHA with a version comment. Dependabot can keep the SHAs current.

- **S-06**
  - **Severity**: low
  - **Evidence**: `.github/workflows/update-prices.yml:14-17` (`contents: write`, `pull-requests: write`, `actions: write`).
  - **Issue**: The price job can write to the repository, open and merge pull requests, and start other workflows. This is needed for its job, but it is broad for a scheduled job that runs third-party code.
  - **Suggestion**: Keep the permissions, and add a comment on why each one is needed. Review whether `actions: write` can be avoided.

- **S-07**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Server/Program.cs:14-21` (`ServeUnknownFileTypes = true`).
  - **Issue**: The local host serves any file in the client folder. It is intended for local runs and the scenario tests, so the risk is small.
  - **Suggestion**: Limit the served types to the ones the client publishes.

- **S-08**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Application/Assistant/AssistantService.cs:37-60` (tool results are added to the prompt) and the price tools in `CryptoDashboard.Application`. Needs verification that all tools are read-only.
  - **Issue**: Tool output is text that goes back into the model's prompt. A tool that returned attacker-controlled text (for example a holder label) could try to steer the model. The impact is limited if the tools only read data.
  - **Suggestion**: State in the code that the tools are read-only, and mark labels from external sources as quoted data in the prompt.

- **S-09**
  - **Severity**: low
  - **Evidence**: `CryptoUpdater/Program.cs:141` (a browser-like User-Agent string, `Mozilla/5.0 (compatible; CryptoUpdater/1.0)`), `CryptoUpdater/Program.cs:145` (a project User-Agent for FRED). Needs verification of each source's terms.
  - **Issue**: The updater presents itself as a browser to some sources. This can conflict with the terms of those sources.
  - **Suggestion**: Use the project's own User-Agent with a contact URL for every source, and check each source's terms.

### Testing and CI

- **T-01**
  - **Severity**: medium
  - **Evidence**: The test project `CryptoDashboard.Presentation.Tests` references MSTest only (see its `.csproj`); no bUnit reference exists in any test project (found by search). It has 15 files with about 72 tests, mostly for helpers.
  - **Issue**: No Razor component is tested in isolation. The logic that lives in pages (D-09) is covered only by the browser scenarios.
  - **Suggestion**: Add bUnit for the components with logic: the home trigger table, the simulator form validation and the holders tabs.

- **T-02** (fixed)
  - **Severity**: medium
  - **Status**: fixed. `EveryTextInTheUi_HasAnEntryInEveryLanguage` fails when a `T("...")` or `F("...")` literal has no entry in any language file. Resource entries that were missing from `Strings.resx` are added, and three texts that had no translation in any language are translated.
  - **Evidence**: `CryptoDashboard.Presentation.Tests/LocalizationTests.cs:99-109` (checks that each resource key has a translation), `CryptoDashboard.Presentation/Localization/Loc.cs:18-19` (a text without a translation is shown as written, in English).
  - **Issue**: A new `T("...")` literal in a page that has no entry in `Strings.resx` passes the tests, and the text shows in English in every language. The test checks only the keys that already exist.
  - **Suggestion**: Add a test that scans the Razor and C# files for `T("...")` and `F("...")` literals and fails when a literal has no entry in `Strings.resx`.

- **T-03**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Presentation/Resources/Strings.resx` (1,342 keys), and `Strings.de.resx`, `Strings.fr.resx`, `Strings.es.resx`, `Strings.it.resx`, `Strings.hu.resx` (1,569 keys each). About 227 keys exist in the German file but not in the English file (compared by key list); the other translation files were not compared key by key.
  - **Issue**: Old translations are left behind when an English text changes. They are harmless, but they grow the files and can hide missing translations.
  - **Suggestion**: Add a test that lists orphan keys in every translation file, and remove them.

- **T-04**
  - **Severity**: medium
  - **Evidence**: The test packages (`Microsoft.Playwright`, `Reqnroll.MSTest`, `Microsoft.AspNetCore.Mvc.Testing`) and the feature files in `CryptoDashboard.Scenarios.Tests/Features/`. No accessibility scanner is referenced.
  - **Issue**: Accessibility problems such as A-02, A-03 and A-05 are not caught by any test.
  - **Suggestion**: Add an automated accessibility scan (for example axe-core through Playwright) on the main pages, and fail the build on serious violations.

- **T-05**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Scenarios.Tests/Features/*.feature` (29 scenarios in 13 files; `Navigation.feature` uses an outline over the menu entries).
  - **Issue**: No scenario covers the holders, cryptography, consensus, derivatives, liquidations, Bitcoin network, alerts firing, the theme and analytics choices, or the assistant chat in use.
  - **Suggestion**: Add one scenario per area, starting with the holders tabs (A-03), the analytics choice and the assistant chat.

- **T-06**
  - **Severity**: medium
  - **Evidence**: `.github/workflows/update-prices.yml:55-58` (the comment says that pushes and pull requests made with `GITHUB_TOKEN` do not start CI), `.github/workflows/ci.yml:3-8` (CI runs on `pull_request`), `.github/workflows/update-prices.yml:78-79` (`gh pr merge --auto ... || gh pr merge` with no `--auto` in the fallback). Branch protection settings are not in the repository.
  - **Issue**: The updater's pull request probably never receives CI checks. If CI is a required check, auto-merge will wait for a check that never runs. The fallback merges directly whenever the `--auto` call fails for any reason, so it could merge with checks still pending if the repository allows it. Needs verification in the repository settings.
  - **Suggestion**: Check the branch protection rules and a recent `price-update-*` pull request. Next: create the pull request with a GitHub App token or another token that can trigger CI, and limit the fallback merge to the "clean status" case that the comment describes.

- **T-07**
  - **Severity**: low
  - **Evidence**: `.github/workflows/update-prices.yml:58-60` (the loop runs four test projects, not `CryptoUpdater.Tests`), `README.md:60-61` (the tests the update run runs).
  - **Issue**: The updater's own tests do not gate the price update. This may be a deliberate choice, but the workflow does not explain it.
  - **Suggestion**: Add `CryptoUpdater.Tests` to the loop, since it is fast, or explain the exclusion in the workflow comment.

- **T-08**
  - **Severity**: low
  - **Evidence**: `.github/workflows/ci.yml` (the Playwright install step runs in each job with `--with-deps`).
  - **Issue**: Chromium is downloaded on each run. The cost is not measured.
  - **Suggestion**: Cache the Playwright browser folder, keyed on the Playwright version.

- **T-09**
  - **Severity**: low
  - **Evidence**: `.github/workflows/ci.yml:45` (the test step has no coverage option); no coverage configuration was found in the tracked files.
  - **Issue**: Coverage is not measured, so the gaps in T-01 and T-05 cannot be seen in numbers.
  - **Suggestion**: Collect coverage in the CI test step and publish it as an artifact, without a threshold at first.

- **T-10**
  - **Severity**: low
  - **Evidence**: `.github/workflows/deploy.yml:77-89` (a 60-second sleep and a second attempt when the Pages deployment fails).
  - **Issue**: The retry is a reasonable workaround for a known race, but it hides a flaky step rather than fixing its cause.
  - **Suggestion**: Keep the retry, and record how often it runs, so that repeated failures are noticed.

### Documentation

- **DOC-01**
  - **Severity**: medium
  - **Evidence**: `README.md:287-292` (the deployment section names only GitHub Pages), `.github/workflows/deploy-azure.yml:1-53` (deploys to Azure Static Web Apps after a successful CI run on `main`, with the root base href).
  - **Issue**: The README does not mention the Azure deployment, so a reader cannot tell which target is live or whether both are. Needs verification of whether the Azure target is in use.
  - **Suggestion**: Either document the Azure workflow, with its secret names and when it runs, or remove it.

- **DOC-02**
  - **Severity**: medium
  - **Evidence**: `README.md:60-61` ("The browser scenarios are not run here; CI runs them on every push to `main`"), `.github/workflows/ci.yml:4` (CI also runs on `pull_request`).
  - **Issue**: The documented trigger for the browser scenarios does not match the configuration. The README is also silent on the fact that the update pull request does not start CI (T-06).
  - **Suggestion**: Correct the README to match `ci.yml`, and document the update pull request behaviour.

- **DOC-03**
  - **Severity**: low
  - **Evidence**: `Pages/Disclaimer.razor:42` ("typed in by hand as approximate values"), `README.md:231` (the supply page, from CoinGecko).
  - **Issue**: The two supply sources (P-04) are described separately, and the relationship is not explained.
  - **Suggestion**: One sentence in the README that says which page uses which source.

- **DOC-04**
  - **Severity**: low
  - **Evidence**: `README.md` (315 lines, covering architecture, the update runbook, the feature catalogue, analytics and licensing).
  - **Issue**: The README mixes the developer guide, the operations runbook and the feature catalogue, so each reader has to scan it for their part.
  - **Suggestion**: Move the update runbook (`README.md:53-111`) into an operations document and the page catalogue into a features document, and link both from the README.

- **DOC-05**
  - **Severity**: low
  - **Evidence**: `README.md:108-111` (the validator rule); `.github/workflows/update-prices.yml` has no link to a runbook.
  - **Issue**: There is no runbook for a stopped update run: what the error means, who reviews the move, and how to confirm and resume. This is the gap behind P-01.
  - **Suggestion**: Add a short runbook with the steps and an example of a confirmed move.

- **DOC-06**
  - **Severity**: low
  - **Evidence**: `Components/MainMenu.razor:49` (the comment says a new page must be added to the menu and to the translations); no checklist or test enforces this.
  - **Issue**: Adding a page involves several places (the route, the menu, the resources and the scenarios), and the steps are only in a code comment.
  - **Suggestion**: Add a "new page" checklist to the README, and a test that every menu route has a page.

- **DOC-07**
  - **Severity**: low
  - **Evidence**: `Pages/Disclaimer.razor:84` (the copyright year is written as text), `Layout/MainLayout.razor:39` (the footer uses `DateTime.Now.Year`).
  - **Issue**: The copyright year is produced two ways. The footer changes with the year, and the licence text does not.
  - **Suggestion**: Take the year from the same source in both places, or state the year of first publication in the licence text only.

- **DOC-08**
  - **Severity**: low
  - **Evidence**: `CryptoDashboard.Presentation/Resources/*.resx` (the English text is the resource key); no document describes this.
  - **Issue**: A contributor does not know that the English text is the key, that a missing translation shows English, or how to add a language.
  - **Suggestion**: Add a short translation guide to the README.

## Prioritised next steps

1. **U-01** Done in PR #241: the caveat is above the trigger table. Still open: rename the Copy action so the levels are not read as orders.
2. **U-02** Done in PR #241: "best-fit" wording in all six languages. Still open: the out-of-sample split (F-01).
3. **D-06** Done in PR #241: a notice shows when stored data could not be read. Still open: the version field.
4. **T-06** Check the branch protection rules and the most recent update pull request; if CI does not run on it, give the update a token that can trigger CI, and limit the fallback merge.
5. **P-01** Document the recovery steps for a stopped price update and add a reviewed override file, so the hourly job does not wait for a code change.
6. **S-01** Done in PR #241: a Content Security Policy with hashes for the inline scripts. Still open: the Azure header and a narrower `connect-src`.
7. **S-02** Document the HTTP assistant transport as development-only, and plan a server-side proxy for any key.
8. **PF-01** Measure the download size of the embedded data, then move the feeds to lazily loaded static files.
9. **A-02** Fixed: simulator field errors are linked to their inputs. Reuse the pattern on the other forms.
10. **T-02** Fixed: a test fails when a `T("...")` or `F("...")` literal has no entry in every language file.

Items marked `needs verification` in their findings, which should be checked on the running app or in the repository settings before any change: A-01, A-04, A-07, D-07, P-02, P-03, P-04, P-05, PF-02, PF-03, PF-04, S-08, S-09, T-06, U-07, U-08 and DOC-01.
