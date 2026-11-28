# CryptoDashboard design review

## Summary

CryptoDashboard is a small, read-only Blazor WebAssembly site. It shows daily prices for six coins, the
latest buy and sell triggers of an RSI strategy, a trade simulator with three strategies, an educational
Gemini Nano page, and an in-browser price assistant. The architecture is clean: the Domain has no
dependencies, the ports live in the Application layer, and the composition root is one file. The main
risks are in the browser-only assistant and the fixed, hand-maintained data pipeline, not in the core
layers.

Findings by severity: **high 3, medium 22, low 20** (45 in total).

## Method and scope

- Read: the composition root (`CryptoDashboard/Program.cs`), all pages and components under
  `CryptoDashboard.Presentation/`, the Domain simulation and strategies, the Application assistant and
  ports, the Infrastructure adapters, the updater, the README and the three workflows.
- Read the scenario feature files and the test layout. Not read in full: the Syncfusion styling, the
  generated price data and the `wwwroot` CSS.
- Not run: manual browser sessions. The scenario tests were run on `main` (19 of 19 passed); the
  observations about the browser console come from one test run on the runtime-async branch.

## Findings

### Usability

- **U-01 (medium)**: The home page shows "Next buy" and "Next sell" as prices with a percentage and a
  strategy name, but the explanation is in a paragraph below the table and in a `title` tooltip.
  Evidence: `CryptoDashboard.Presentation/Pages/Home.razor` (table cells, `chart-hint` paragraph).
  Suggestion: add a short legend next to the table heading, and show the strategy name in the cell tooltip too.
- **U-02 (medium)**: The simulator defaults to an initial buy of 1000 USD with no currency unit shown next to
  the coin, and the results do not state the time range that was simulated.
  Evidence: `Pages/Simulator.razor:385`. Suggestion: show the first and last simulated day in the result header.
- **U-03 (medium)**: The coin page and the simulator both need the user to know the coin symbol (`BTCUSDT`) in
  the URL. Suggestion: accept the name or the ticker (`bitcoin`, `BTC`) and redirect to the canonical URL.
  Needs verification of the routing code on the coin page.
- **U-04 (low)**: Price figures on the home page show `$` in front of the number, but the volume column has
  no unit and uses a compact format. Suggestion: add a column header unit or a tooltip for the abbreviations.
- **U-05 (low)**: The "n/a" value for a missing trigger does not say why (no signal in the history, or no
  optimal parameters). Suggestion: a tooltip with the reason.
- **U-06 (medium)**: The assistant panel is hidden with a hint when Gemini Nano is not available, and the hint
  links to a separate page. Users with the HTTP transport get no hint at all about how to configure it.
  Evidence: `Components/AssistantChat.razor` (availability branches). Suggestion: show the same hint with the
  configuration steps when the HTTP transport is selected but unreachable.
- **U-07 (low)**: The assistant prompt says "Ask about a coin or a period…" but gives no example questions.
  Suggestion: three clickable example prompts.
- **U-08 (low)**: The trade simulator has no reset to defaults; changing the coin applies the optimal defaults
  (`@bind:after="ApplyOptimalDefaults"`), and manual edits of the parameters are lost silently.
  Suggestion: a "Reset to optimal" button and a visible note when the parameters are not the optimal ones.

### Accessibility

- **A-01 (medium)**: The home table has a visually hidden caption and `scope` attributes, which is good, but the
  row action button is labelled "Chart" while the link on the coin name goes to the same page. Two links to one
  target add noise for screen-reader users. Suggestion: remove the duplicate or differentiate the labels.
- **A-02 (medium)**: Colour is the only cue for a positive or negative change (`PriceStyle.ChangeClass`,
  `text-success` and `text-danger`). Suggestion: add a sign character (`+`/`−`) that is already present in the
  percentage text and state the direction in an accessible label for the buy and sell triggers.
  Needs verification of the rendered text.
- **A-03 (low)**: The `brand-mark` in the layout is hidden from assistive technology, which is correct, but the
  navigation has no current-page indicator (`aria-current`). Needs verification in `Layout/MainLayout.razor`.
- **A-04 (medium)**: The price-change tables hide the 30-day, day high, day low and volume columns below the
  large breakpoints (`d-none d-lg-table-cell`). Users on phones lose the day range without a way to see it.
  Suggestion: a details row or a card view on small screens.
- **A-05 (low)**: Charts (Syncfusion) need text alternatives. Suggestion: a data table or a summary sentence
  under each chart.

### Functionality: missing or possible features

- **F-01 (high)**: There is no way to add or remove a coin without a code change. The six coins are a fixed
  array in `Infrastructure/Prices/EmbeddedPriceHistory.cs:14-21`, and the files come from the updater. Suggestion:
  read the coin list from the data (the `updated.txt` pattern already exists) or from one configuration file
  used by both the updater and the UI.
- **F-02 (medium)**: The data is only updated by a manual or scheduled job that commits files. Users cannot see
  a last-updated time per coin. Suggestion: show the last candle date per coin on the home table and in the
  footer (the data exists in `LastUpdatedUtc`).
- **F-03 (medium)**: No watchlist or favourites, although the table is the main view. Suggestion: local storage
  favourites that pin rows to the top.
- **F-04 (medium)**: The simulator cannot be shared. Its parameters are not in the URL, so a result cannot be
  bookmarked or linked. Suggestion: query-string state for the coin, strategy, fee and parameters.
- **F-05 (low)**: No export. Suggestion: CSV download of the price history and of the simulated trades.
- **F-06 (low)**: No comparison view: a coin against buy and hold, or two strategies side by side.
- **F-07 (medium)**: The simulator reports a final value, but no drawdown, number of trades, or win rate.
  Suggestion: add those metrics next to the equity curve. Needs verification of the result model in
  `Domain/Simulation/Simulation.cs`.
- **F-08 (low)**: The assistant cannot answer questions about the signal strategy itself. Suggestion: a tool
  that explains the stored parameters of a coin.
- **F-09 (low)**: No dark-mode toggle. Needs verification of whether the Syncfusion theme supports it in the
  current styling.

### Architecture and code design

- **C-01 (medium)**: `EmbeddedPriceHistory` loads all coins on first access and keeps them for the life of the
  app. This is fine for six small files, but it has no bound if the data grows. Suggestion: document the
  expected size, or load per coin on demand.
- **C-02 (medium)**: The composition root registers the Gemini Nano options before the HTTP options are read.
  `GeminiNanoConfiguration.Read` runs once; a change to `appsettings.json` needs a rebuild. This is expected for
  a static site, but it should be documented next to the settings table in the README.
- **C-03 (low)**: The strategy identifiers (`StrategyKind`) are used by the page `@code` blocks and by the
  domain. A single mapping table from enum to display name would avoid repeating the labels in the pages.
- **C-04 (medium)**: The `CryptoDashboard.Presentation` project carries Syncfusion and the pages. Keeping the
  Presentation layer free of Syncfusion types, and wrapping the chart and assistant components behind small
  interfaces, would make a future UI change cheaper. Needs verification of how many Syncfusion types leak.
- **C-05 (low)**: The `Version` for the Presentation project is built from `GITHUB_RUN_NUMBER`. Local builds show
  `0.0.0.0`. Suggestion: document it or show "local build" in the footer when the number is 0.

### Data and price history

- **D-01 (high)**: The price history is a committed, gzip-compressed file per coin, and the README says that a
  push to `main` deploys the site. A bad update therefore reaches production on the next push. Suggestion: a
  CI check that validates the candle count, the date order and the absence of gaps before the deploy.
- **D-02 (medium)**: The updater downloads from Yahoo Finance, which has no stated licence for this use. The
  disclaimer and the third-party notices do not mention the data source's terms. Needs verification and a
  legal review before adding more data.
- **D-03 (medium)**: The trigger levels assume a daily candle close and the next day's open. A user who checks
  the page at another time of day may misread the trigger. The text explains this, but the table does not show
  the timing. Suggestion: show "as of the close of <date>" next to the trigger.
- **D-04 (low)**: There is no handling of missing days in the history (weekends are a problem for some
  markets, not for crypto). Needs verification that the updater keeps a continuous daily series.

### Performance

- **P-01 (medium)**: The WebAssembly download includes the full embedded history and all Syncfusion assets. The
  scenario run logs show the framework files and the ICU data (`icudt_EFIGS`) fetched on every page load. Needs
  verification: measure the published download size. Suggestion: lazy-load the simulator and the assistant if the
  size is significant.
- **P-02 (low)**: The home page recalculates the signals for each coin on every render. Cache the results in the
  component state, since the history is static.
- **P-03 (medium)**: The runtime-async opt-in changed the startup path of the WebAssembly client: with it enabled,
  the client failed on startup in the browser (`ManagedError` in `runMain`). The client projects therefore stay
  on the default. Re-test before enabling it there.

### Security and privacy

- **S-01 (high)**: The Gemini Nano HTTP transport reads an `ApiKey` from `wwwroot/appsettings.json`, which is a
  public file. The README warns about this, but the file is still in the repository. Suggestion: remove the key
  field from the public file, or read it only from a server-side proxy.
- **S-02 (medium)**: The Syncfusion license key is written into `appsettings.json` only in CI, which is correct.
  Make sure that the local `appsettings.json` never gets the real key committed. A pre-commit or CI check that
  fails on a non-empty key would enforce this.
- **S-03 (medium)**: Google Tag Manager loads at page start from `googletagmanager.com` (`wwwroot/index.html:16`).
  The site has no visible consent banner. Depending on the audience, a consent choice may be needed. Needs
  verification against the applicable privacy rules.
- **S-04 (low)**: The disclaimer page links the licence and the third-party notices. The site has no
  privacy-policy page. Suggestion: add one that covers analytics and the local browser model.

### Testing and CI

- **T-01 (medium)**: The browser scenarios are the only tests of the WebAssembly client, and they are slow
  (about 1 min 50 s for 19 scenarios). A timeout in one scenario takes a minute to report. Suggestion: reduce
  the Playwright timeouts for the local runs and keep the full timeout in CI.
- **T-02 (medium)**: The CI builds with `-warnaserror`, which is strict and good. The scenario run logs a 404 for
  `CryptoDashboard.styles.css` on the coin page. This was observed in one run; verify whether it also happens on
  `main` and fix the missing asset if it does.
- **T-03 (low)**: No accessibility test. Suggestion: an automated axe check in the Playwright scenarios for the
  home and coin pages.
- **T-04 (low)**: The Domain has unit tests, but the price-data loader has no test that checks the candle count
  and the order of a real file. Add one.

### Documentation

- **G-01 (low)**: The README does not describe the trigger semantics in the same words as the page. Align the
  wording (`trigger`, `next buy`, `next sell`) in both places.
- **G-02 (low)**: The `Documentation/` folder did not exist before this review. Add an index page that links the
  architecture overview, this review and the README sections.
- **G-03 (low)**: The README has a "Local development" section with a single command. Add the expected
  prerequisites (.NET SDK version from `global.json`, Chrome for the Gemini Nano features).

## Prioritised next steps

1. **S-01**: remove the API key from the public `appsettings.json` (high).
2. **D-01**: add a data validation step before the deploy (high).
3. **F-01**: derive the coin list from one source (high).
4. **T-02**: confirm the missing `styles.css` 404 and fix it if it is on `main` too.
5. **P-03**: re-test runtime async on the client before enabling it there.
6. **U-01** and **D-03**: explain triggers where the numbers are shown, with the as-of date.
7. **A-02**: do not rely on colour alone for changes and triggers.
8. **F-02**: show the last candle date per coin.
9. **S-03**: decide on consent for the analytics tag.
10. **A-04**: give small screens access to the hidden columns.
