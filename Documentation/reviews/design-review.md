# CryptoDashboard design review

## Summary

CryptoDashboard is a small Blazor WebAssembly site with a clean layer split: the Domain has no dependencies,
the ports sit in the Application layer, and the Infrastructure adapters are wired in one composition root.
The main risks are not in the layers. They are in what the site presents as current and in how the data
reaches production. The newest price row is a day that was still open when the file was written, and it is
shown as the latest close, the 24h change and an input to the trigger levels. The hourly updater merges its
output to `main` without any data check, and the deploy does not wait for the tests. The "next buy" and
"next sell" levels ignore the strategy's current position, so their tooltip can be wrong. The HTTP assistant
transport reads a bearer token from a public settings file, and analytics loads before any notice. The
accessibility basics are in place (skip link, focus moved to the page heading on navigation, labelled
tables, `aria-pressed` on range buttons, reduced-motion rules). The gaps are in focus styling, live status
messages, chart text alternatives and automated accessibility checks.

Findings by severity: **high 4, medium 36, low 53** (93 in total). See the counts at the end of the
document.

## Method and scope

- Read (no build, no run): `README.md`; `CryptoDashboard/Program.cs`, `Configuration/GeminiNanoConfiguration.cs`,
  `wwwroot/appsettings.json`, `wwwroot/index.html`, `wwwroot/css/app.css` (focus, form, nav and reduced-motion
  rules), `wwwroot/js/gemini-nano.js`; every page under `CryptoDashboard.Presentation/Pages/`, the layout,
  `App.razor`, `Components/AssistantChat.razor`, the services, charts and DI; the Domain simulation,
  strategies, optimizer, optimal defaults and trading signals; the Application assistant, tools and ports,
  price, market-cap and formatting code; the Infrastructure price adapters, the Gemini Nano browser client and
  prompt translation, and the OpenAI-compatible client; `CryptoUpdater/Program.cs`; `CryptoDashboard.Server/Program.cs`;
  `.github/workflows/ci.yml`, `deploy.yml`, `update-prices.yml`; the feature files, step and support code
  of `CryptoDashboard.Scenarios.Tests/`; the unit test files (declarations and method names).
- Read-only data checks: the candle files were decompressed to stdout or read in Python in isolated mode
  (`python3 -I`). I counted rows per coin, checked dates for duplicates, gaps and order (none found), and read
  the last rows and `updated.txt`. No file was changed.
- Read-only git: `git log` for the data folder, `git ls-files`, `git status`.
- Counted, not run: `[TestMethod]` attributes per test project (Application 38, Domain 44, Infrastructure 29,
  Presentation 12, 123 in total, not counting `DataRow` cases) and Reqnroll scenarios (13 scenarios, 21
  generated cases, counted from the feature files).
- Not run: `dotnet build`, `dotnet test`, the browser scenarios, the app in a browser, the updater, and the
  workflows. Not measured: WebAssembly download size and start-up time, the optimizer's run time, colour
  contrast, screen-reader behaviour, Syncfusion's built-in accessibility, and the Chrome built-in model. Items
  that depend on these are marked `needs verification`.
- Files not read in full: `GeminiNanoPromptTests.cs`, `OpenAiChatClientTests.cs`, `AssistantServiceTests.cs`,
  `PriceHistoryToolsTests.cs`, the Syncfusion theme and the generated `.feature.cs` files. Statements about the
  tests come from the test names and attributes only.
- Replaces the earlier version of this file. Each earlier finding was re-checked against the code. Removed,
  because the current code does not support them: the simulator trade table already shows the drawdown and the
  trade count (earlier F-07); the initial-buy field is labelled "(USD)" and the dashboard volume header says
  "Volume (USDT)" (earlier U-02, U-04); the signal list is computed once in `OnInitialized`, not on each render
  (earlier P-02); `NavLink` sets `aria-current` itself (earlier A-03); no file references `styles.css` (earlier
  T-02); the data has no gaps or duplicates (earlier D-04); the Syncfusion types in Presentation follow the
  README's design (earlier C-04). Kept with a changed scope: the license-key and bearer-token points (S-01,
  S-02; the `ApiKey` field is empty in the committed file, so S-01 is latent), and the hidden columns (A-05). Not
  reproduced and removed: the client start-up failure with runtime-async (the test projects opt in, the client
  does not; no run was made here), and the slow-test timing (not measured).
- Sensitive values: no API key, license key, analytics container ID or personal data is copied into this document.

## Findings

Severity: `high` = broken or misleading for users, or a correctness or safety risk; `medium` = clear friction
or gap; `low` = polish.

### Usability

- **U-01 (medium)**: Simulator results do not follow the inputs. Changing the coin, strategy, amount, fee or
  the strategy parameters leaves the cards, comparison table and chart showing the previous run until
  "Run simulation" is pressed, and nothing says so.
  Evidence: `CryptoDashboard.Presentation/Pages/Simulator.razor:36, 45, 53, 57` (inputs with no run trigger),
  `:113` (Run button), `:574-578` (only range selection runs), `:599-639` (`Run`).
  Suggestion: smallest: show "Settings changed, run the simulation again" when the form differs from the
  values captured at the last run. Larger: run on change with a short debounce.

- **U-02 (medium)**: Choosing a coin silently overwrites typed strategy parameters.
  Evidence: `Simulator.razor:36` (`@bind:after="ApplyOptimalDefaults"` on the coin select), `:560-572`
  (replaces fast, slow, RSI period and both levels), `:92-97` (the hint appears only for the optimal case).
  Suggestion: smallest: apply the coin's optimal values only when the current parameters still equal the
  previous coin's optimal values. Otherwise add a "Reset to optimal values" button.

- **U-03 (medium)**: Three of six coins are reachable only by a typed URL or from the market cap page.
  The dashboard and the simulator list only Bitcoin, Ethereum and Solana. Evidence:
  `CryptoDashboard.Application/Prices/DisplayedCoins.cs:58` (`DefaultSymbols`), `Pages/Home.razor:193`,
  `Pages/Simulator.razor:450` (both use `DisplayedCoins.Default`), `Pages/Home.razor:33-35` ("Coins tracked"
  shows 3), `Pages/MarketCap.razor:29` (shows 6), `Pages/MarketCap.razor:13-14` ("the coins tracked in this
  dashboard"). Suggestion: show all six coins on the dashboard (the table is short), or add a visible
  "Show all six" control. Make the market cap copy name the set it covers.

- **U-04 (medium)**: Invalid simulator settings are reported only after a run, and not against the field.
  Evidence: `Simulator.razor:53-57, 66-88` (only `min`/`max` attributes), `:132-135` (generic alert),
  `:635-638` (only `ArgumentException` is caught), and the constraints at
  `CryptoDashboard.Domain/Simulation/TradingStrategies.cs:37-45, 80-88` (for example slow must be longer than
  fast). Suggestion: validate on change, show a message next to the field, set `aria-invalid` and
  `aria-describedby`, and disable Run while the form is invalid.

- **U-05 (medium)**: "Buy signals" and "Sell signals" cards count the most recent change of each strategy,
  however old it is. Evidence: `Pages/Home.razor:47-56` ("Latest buy signals, all strategies"),
  `CryptoDashboard.Domain/Simulation/TradingSignals.cs:36-50` (returns the latest change, with no age limit),
  `Home.razor:157-166` (the list shows "N days ago"). Suggestion: relabel as "Last signal" with the date range,
  show the current position per strategy ("invested" or "in cash"), or limit the count to recent signals.

- **U-06 (low)**: Green and red mean price rise and fall elsewhere, but on the dashboard "Next buy" is green
  and "Next sell" is red, and the buy and sell stat cards use the same colours. Evidence:
  `Services/PriceStyle.cs:6-7`, `Pages/Home.razor:103, 117, 46-56, 157-159`. Suggestion: use neutral colour
  plus a text or icon label for triggers. Keep green and red for changes.

- **U-07 (medium)**: "24h", "7d" and "30d" are changes between daily closes, and "24h" is the change from the
  previous day's close, not a rolling 24 hours. The newest candle may be partial (D-01), which makes the label
  wrong in practice. Evidence: `Pages/Home.razor:73-75`, `Pages/MarketCap.razor:60`, `Pages/CoinDetail.razor:43`
  ("vs previous day"), `CryptoDashboard.Domain/Prices/CoinPrice.cs:15-24`. Suggestion: label as "1 day" and
  add a tooltip that says the days are UTC daily candles.

- **U-08 (low)**: "Total market cap" is the total of the six tracked coins, not of the market. The explanation
  is in the lead paragraph only. Evidence: `Pages/MarketCap.razor:13-14, 27-29`. Suggestion: rename to "Tracked
  total market cap" and keep the note under the table.

- **U-09 (low)**: Compact formatting can show "1,000.00M" just below a billion. The unit is chosen before
  rounding. Evidence: `CryptoDashboard.Application/Formatting/PriceFormatting.cs:150-161` (for 999,999,999 the
  value is 999.999999 with the suffix M, which rounds to 1,000.00). Found by reading the code, not executed.
  Suggestion: choose the unit after rounding, and add a unit test for the boundary (the existing
  `Compact_UsesTrillionsBillionsAndMillions` test does not cover it).

- **U-10 (low)**: "n/a" in the trigger columns does not say why. Three cases return null: no optimal parameters,
  the level has already been passed, or no level exists within the search limit. Evidence:
  `Pages/Home.razor:111, 125`, `TradingSignals.cs:88-90, 101-106`. Suggestion: a tooltip with the reason.

- **U-11 (medium)**: The assistant shows no progress during tool rounds and offers no way to stop a request or
  clear the conversation. Evidence: `Components/AssistantChat.razor:71` (no `onToolCalled` callback and no
  cancellation token passed), `CryptoDashboard.Application/Assistant/AssistantService.cs:30-34, 36-41` (the
  callback and token exist; each round is a full model call), no clear control in `AssistantChat.razor`.
  Suggestion: pass the callback and show "Looking up BTC prices", then add Stop and Clear buttons wired to the token.

- **U-12 (low)**: The assistant is the last block on the dashboard, below the tables, and has only a placeholder
  to guide the first question. Evidence: `Pages/Home.razor:173`, `Components/AssistantChat.razor:34-41`.
  Suggestion: three example questions as buttons.

- **U-13 (low)**: The "Auto" button is explained only by a tooltip. Tooltips are not shown on touch devices, and
  the in-sample caveat appears only after the run. Evidence: `Simulator.razor:110-112` (`title` only), `:172-175`.
  Suggestion: label it "Find best parameters" and show one sentence about what it does before the run.

- **U-14 (low)**: The simulator address bar carries all settings, but no control copies or shares the link.
  Evidence: `Simulator.razor:531-557` (`SyncUrl` with `replace: true`), `CryptoDashboard.Presentation/Services/SimulatorLink.cs`.
  Suggestion: a "Copy link" button that writes to the clipboard through JavaScript interop.

- **U-15 (low)**: The coin chart hint says "Use the toolbar to reset", but the chart settings in the markup do not
  configure a toolbar or a reset control. Evidence: `Pages/CoinDetail.razor:81, 93-95`. Needs verification: a
  Syncfusion default may show a toolbar. Suggestion: check in the running app; if there is none, add a plain
  "Reset zoom" button or remove the sentence.

- **U-16 (low)**: The coin pages show the first available date only as a list position. SOL's history starts on
  2020-04-10, so its "3Y" and "All" ranges cover less time than the others, and the page does not say so.
  Evidence: the candle file for SOLUSDT has 2,425 rows from 2020-04-10, the others 2,525 from 2020-01-01 (read-only
  check); `Pages/CoinDetail.razor:159-167, 254-263`. Suggestion: show "History from <date>" in the coin header.

- **U-17 (low)**: "Gemini Nano" is a main navigation item for a diagnostic page. Evidence:
  `Layout/MainLayout.razor:17`, `Pages/GeminiNano.razor:9-18`. Suggestion: move it to the footer, or leave it
  reachable only from the assistant's "Why, and how to enable it" link.

- **U-18 (low)**: Times are shown in UTC without saying that a daily candle is a UTC day. Evidence:
  `Pages/Home.razor:199-201`, `Pages/MarketCap.razor:116-118`. Suggestion: "daily candle, UTC day" in the lead text.

- **U-19 (low)**: The footer shows the build version, and a local build shows `v0.0.0.0` with no label that it is a
  local build. Evidence: `CryptoDashboard.Presentation/Layout/MainLayout.razor:11`, `CryptoDashboard/CryptoDashboard.csproj:8-11`
  (version `0.0.0.<run number>`, local 0), `CryptoDashboard.Presentation/Services/AppInfo.cs:8-16`. Needs verification of the
  exact string the SDK writes for the informational version. Suggestion: show "local build" when the build number is 0.

### Accessibility

- **A-01 (medium)**: Form controls drop the browser focus outline and rely on a faint shadow for the focus state.
  Evidence: `CryptoDashboard/wwwroot/css/app.css:809-812` (focus shadow at 25% alpha), `:815-817`
  (`.form-control:focus-visible { outline: none }`), `:833-837` (`outline: none` for form controls and check
  boxes). Suggestion: keep a solid 2px outline in the blue token on inputs. Needs verification: the contrast of the
  focus indicator against its background has not been measured.

- **A-02 (medium)**: Status text is not announced. Download progress, bridge errors, test-prompt results and
  simulator errors are plain elements with no live region. Evidence: `Pages/GeminiNano.razor:36, 59, 71-76,
  80, 95-104`, `Pages/Simulator.razor:132-135`. Suggestion: `role="status"` for progress and results and
  `role="alert"` for errors.

- **A-03 (low)**: The download progress bar has no accessible name, while the simulator's optimizer bar has one.
  Evidence: `Pages/GeminiNano.razor:71-75` against `Pages/Simulator.razor:124`. Suggestion: `aria-label` and a
  visible percentage.

- **A-04 (medium)**: The charts have no text alternative. The coin chart is backed by the daily table, but the
  simulator's equity curve and buy and sell markers have no text version apart from the summary cards.
  Evidence: `Pages/CoinDetail.razor:84-109` (table at `:113-145`), `Pages/Simulator.razor:277-320` (summary and
  trades at `:213-273, 324-358`). Suggestion: a sentence under each chart with the start, end and maximum drawdown,
  and an accessible name on the chart. Needs verification of what Syncfusion exposes to assistive technology.

- **A-05 (medium)**: Columns are hidden on small screens with no way to reach them. Day high and low, 30-day
  change and volume are hidden on the dashboard, volume on the coin page, and supply on the market cap page.
  Evidence: `Pages/Home.razor:75-78`, `Pages/CoinDetail.razor:126`, `Pages/MarketCap.razor:57`. Suggestion: a
  details row with an `aria-expanded` button, or a card layout on small screens.

- **A-06 (low)**: The trades table is a scrolling region without a keyboard focus stop or a name. Evidence:
  `Pages/Simulator.razor:331` (inline `max-height` and `overflow-y: auto` on a `div` with no `tabindex`).
  Suggestion: `tabindex="0"`, `role="region"` and an `aria-label`. Needs verification in the target browsers,
  which may already make scrollers focusable.

- **A-07 (low)**: The error banner's dismiss control is a glyph in a `span`, with no role and no name.
  Evidence: `CryptoDashboard/wwwroot/index.html:32-36`. Suggestion: a `button` with `aria-label`, or remove the
  dismiss control and keep the reload link.

- **A-08 (low)**: The chat control is a third-party component whose keyboard and screen-reader behaviour is not
  tested. Evidence: `Components/AssistantChat.razor:39-41` (`SfAIAssistView`). Suggestion: add it to the
  accessibility scan (T-03) and check the send action by keyboard.

- **A-09 (low)**: Each coin row has two links with the same target, the name and "Chart". Evidence:
  `Pages/Home.razor:90, 129` (the chart button has an `aria-label` that repeats the coin name). Suggestion: keep one
  link, or give the chart link a clearly different name.

- **A-10 (low)**: Contrast of muted text, status badges and the navigation's translucent text has not been measured.
  Evidence: `Pages/Home.razor:111, 125` (`text-muted`), `app.css:213` (`rgba(255,255,255,0.82)` navigation text).
  Needs verification with a contrast tool. Suggestion: adjust the tokens where the ratio is below 4.5:1.

### Functionality (missing features, and correctness of what is offered)

- **F-01 (high)**: The "next buy" and "next sell" levels ignore the strategy's current position. The RSI rule
  holds a position once RSI falls below the buy level and releases it only above the sell level. A trigger
  that matches the position already held changes nothing, but the tooltip says it "would change its decision".
  Evidence: `CryptoDashboard.Domain/Simulation/TradingSignals.cs:84-107` (levels depend only on the RSI after a
  hypothetical close), `TradingStrategies.cs:111-125` (sticky `holding` flag), `Pages/Home.razor:79-80` (tooltip),
  `Home.razor:139-141` (caption). Suggestion: compute and show the current position per coin from the last RSI
  state. Show only the side that would change it, or label the other side "no change while invested". Needs
  verification: I did not compute the current state for each coin. Add a test for a coin that is already held.

- **F-02 (medium)**: The stored "optimal" parameters are fitted to the same history they are used on, and the
  dashboard shows their levels without that caveat. Evidence: `CryptoDashboard.Domain/Simulation/OptimalDefaults.cs:116-126`
  ("fitted to ... history, not what will work next"), `Pages/Simulator.razor:95, 173-174` (caveat present),
  `Pages/Home.razor:61-64, 139-141, 143-147` (no such caveat; "stored optimal parameters" only),
  `Pages/Disclaimer.razor:13-20` (general not-advice text, no backtest caveat). Suggestion: add one sentence to
  the trigger and signal sections and a "Backtests and triggers" paragraph to the disclaimer.

- **F-03 (medium)**: The assistant's reply parser treats any JSON object with a non-empty `tool_calls` array as
  a request to run tools. It takes the text from the first `{` to the last `}`, so a plain answer that quotes
  JSON can run a tool or be dropped. Evidence: `CryptoDashboard.Infrastructure/Assistant/BrowserGeminiNano/GeminiNanoPrompt.cs:126-175`
  (`ParseReply`, `:128-131`). Suggestion: accept a tool call only when the whole reply, trimmed, is the JSON
  object, or ask the model for a tagged block. Add tests with prose that contains braces. A test file exists,
  `CryptoDashboard.Infrastructure.Tests/GeminiNanoPromptTests.cs`, which I did not read in full.

- **F-04 (medium)**: The assistant's wording claims more than the code guarantees. The chat says the model
  "quotes the data rather than recalling prices". Nothing checks the figures in an answer against tool results.
  Evidence: `Components/AssistantChat.razor:34-37`, `AssistantService.cs:81-84` (instruction only). Suggestion:
  soften the sentence ("answers come from the tools; check the figures"). Optionally, flag numbers that do not
  appear in any tool result.

- **F-05 (low)**: The trade table has no fee column, although fees are part of every result. Evidence:
  `Pages/Simulator.razor:335-340`, `TradeSimulator.cs:110-127`, `Simulation.cs:155`. Suggestion: a fee column and a
  total-fees card.

- **F-06 (low)**: The initial buy happens on the first day whatever the strategy says, so SMA and RSI runs can start
  invested. The rule is documented in the domain code only. Evidence: `TradeSimulator.cs:8, 56-59`. Suggestion:
  state it in the simulator lead and in the strategy's result card.

- **F-07 (low)**: No CSV export of the history or the simulated trades. Evidence: no export code in the pages;
  `Pages/CoinDetail.razor:113-145` (table only). Suggestion: a download link that writes the in-memory candles
  or trades as CSV.

- **F-08 (low)**: The simulator reports final value, return, drawdown and trade count, but no time in the market
  and no annualised return for periods longer than a year. Evidence: `Pages/Simulator.razor:180-211`.
  Suggestion: add both, and label the periods.

- **F-09 (low)**: No dark mode: the site declares `color-scheme: light`. Evidence: `app.css:60-62`. Suggestion: a
  `prefers-color-scheme` palette. Needs verification of the Syncfusion theme.

- **F-10 (low)**: Only USD prices and English text are offered. Evidence: `Services/`, `Application/Formatting/PriceFormatting.cs`
  (invariant culture), `CryptoDashboard/wwwroot/index.html:2` (`lang="en"`). Suggestion: a product decision, recorded in the README.

- **F-11 (low)**: No watchlist or favourites. Evidence: no storage code in `Presentation`. Suggestion: local
  favourites that pin rows; low priority with six coins.

- **F-12 (low)**: The assistant cannot explain the stored parameters of a coin, although the app holds them. Evidence:
  `CryptoDashboard.Application/Assistant/PriceHistoryTools.cs` (four tools, none returns `OptimalDefaults`),
  `CryptoDashboard.Domain/Simulation/OptimalDefaults.cs:128-146`. Suggestion: a fifth read-only tool that returns the
  stored defaults with the in-sample caveat.

### Architecture and code design

- **C-01 (medium)**: The simulator page holds the whole workflow in about 360 lines of code-behind: state,
  URL sync, the optimizer orchestration, strategy creation and result shaping. Evidence:
  `Pages/Simulator.razor:363-721`. Suggestion: move the comparison and the "optimise then run" steps into an
  Application use case or a view model, and keep the page as bindings. This makes them testable without rendering.

- **C-02 (medium)**: The coin list is defined in at least six places, and the price-tool descriptions also name
  the six symbols. Evidence: `CryptoDashboard.Infrastructure/Prices/EmbeddedPriceHistory.cs:14-22`,
  `CryptoDashboard.Application/Prices/CirculatingSupply.cs:38-46`,
  `CryptoDashboard.Domain/Simulation/OptimalDefaults.cs:130-138`, `DisplayedCoins.cs:58`,
  `CryptoUpdater/Program.cs:28`, `.github/workflows/ci.yml:53`,
  `CryptoDashboard.Application/Assistant/PriceHistoryTools.cs:78, 114, 159`. Suggestion: one catalogue (symbol,
  name, data ticker, default flag) in the Domain, used by the updater, the Infrastructure loader and the
  UI. Adding a coin is then one edit plus the regenerated defaults.

- **C-03 (medium)**: Simulator amounts use two different bases. The domain's own comment says the amount is the
  value before the fee, but the buy amount is after the fee. Evidence: `Domain/Simulation/Simulation.cs:155`
  (doc: "Amount is the traded value in USD before the fee"), `TradeSimulator.cs:110-112` (buy: `bought * price`,
  which is `cash * (1 - fee)`), `TradeSimulator.cs:125-127` (sell: `quantity * price`, before the fee), and
  the column header `Pages/Simulator.razor:339`. No test reads `Amount` (checked by name). Suggestion: one
  definition (gross value), store the fee in its own field, and add a test that checks both sides.

- **C-04 (low)**: The Presentation test project references the host project so that it can test the
  configuration binder, which lives in the host. Evidence: `CryptoDashboard.Presentation.Tests/CryptoDashboard.Presentation.Tests.csproj:23`,
  `PresentationTests.cs:3`, `CryptoDashboard/Configuration/GeminiNanoConfiguration.cs:1-31`. Suggestion: move
  the binder to a small configuration class library, or test it from the host's test project.

- **C-05 (low)**: The host registers a scoped `HttpClient` that nothing injects. Evidence:
  `CryptoDashboard/Program.cs:26`; the only `HttpClient` consumer is `OpenAiChatClient`, which is created with its
  own client (`CryptoDashboard.Infrastructure/DependencyInjection.cs:143`). Suggestion: delete the registration.

- **C-06 (low)**: An Application port carries display text. Evidence: `CryptoDashboard.Application/Assistant/IChatCompletionClient.cs:102`
  ("for display"), `CryptoDashboard.Infrastructure/Assistant/BrowserGeminiNano/BrowserGeminiNanoClient.cs:19`
  (returns "Gemini Nano, in this browser"). Suggestion: a kind value in the port, with the wording in the
  Presentation layer.

- **C-07 (low)**: Failures are swallowed without any log. Evidence: `BrowserGeminiNanoClient.cs:43-46` (every
  availability error becomes "unavailable"), `:57-60`, `CryptoDashboard.Infrastructure/Prices/EmbeddedPriceHistory.cs:61-65`
  (a missing data file is skipped without a message). Suggestion: an `ILogger` writing to the browser console,
  and the last error on the Gemini Nano status page.

- **C-08 (low)**: Invalid settings fall back silently. An unknown `Transport` value becomes the browser transport
  without a message. Evidence: `CryptoDashboard/Configuration/GeminiNanoConfiguration.cs:17-19`, and the same
  pattern for temperature and rounds at `:23-28`. Suggestion: report the ignored value on the Gemini Nano page.

- **C-09 (low)**: A tool on a coin with no candles would throw, and the error is hidden as a tool failure.
  Evidence: `PriceHistoryTools.cs:190` (`coin.Candles[0]` when the list is empty), `AssistantService.cs:72-75`
  (the exception becomes text). Suggestion: guard the empty case.

- **C-10 (low)**: The Presentation pages repeat the same range table and labels. Evidence:
  `Pages/CoinDetail.razor:159-167` and `Pages/Simulator.razor:373-381` (identical `Ranges` arrays). Suggestion: one
  constant in the Presentation services.

- **C-11 (low)**: A stale build-output folder, `CryptoDashboard.Tests/`, sits in the repository root with only
  `bin` and `obj` and is not in `CryptoDashboard.slnx`. Evidence: the folder listing, and the solution's project
  list. Suggestion: delete it locally.

### Data and price history

- **D-01 (high)**: The newest candle is still open and is presented as a final daily close. The updater writes
  the current UTC day, and the file written at 2026-11-29 00:28:26 UTC ends with a row dated 2026-11-29. For
  BTCUSDT that row's high equals its open, which is consistent with a partial day. Evidence:
  `CryptoUpdater/Program.cs:12-13` (documents that the still-open day is refreshed), `:59` (today from the
  UTC clock), `:111` and `:115` (fetch up to today), `CryptoDashboard.Infrastructure/Data/updated.txt`, the last
  row of each file (read-only check). The row is then used as the latest candle (`Pages/Home.razor:40-42`),
  the latest close and 24h change (`Home.razor:93-94`, `Pages/CoinDetail.razor:34`), and the base of the signal
  dates and trigger levels (`TradingSignals.cs:56-75, 84-107`). Needs verification of the partiality against the
  source. Suggestion: smallest: label the newest row "day in progress" everywhere. Better: write only closed days,
  by requesting data up to yesterday, and test that no candle is dated after yesterday's UTC date.

- **D-02 (high)**: Price updates are merged to `main` and published automatically with no data check. Evidence:
  `.github/workflows/update-prices.yml:4-6` (hourly), `:47-51` (commit when files change), `:60-69` (pull
  request with squash auto-merge), `:73-74` (deploy dispatched), `CryptoUpdater/Program.cs:64-73` (only per-coin
  error handling), and no validation step anywhere. A partial or wrong download reaches the public site and the
  signals within the hour. Suggestion: validate before the merge: row counts do not fall, no gaps, no duplicate
  or future dates, no single-day move above a set limit without review, and the data tests pass.

- **D-03 (medium)**: One failing coin stops the commit of all coins. The updater counts failures and exits with
  code 1 (`CryptoUpdater/Program.cs:64-73, 85`), and the update step has no `continue-on-error`
  (`update-prices.yml:37-38`), so the commit step does not run. Needs verification with a failing run; this is the
  usual Actions behaviour. Suggestion: commit the coins that succeeded and report the failed one, or use
  `continue-on-error` with a summary.

- **D-04 (medium)**: History files are overwritten in place. Evidence: `CryptoUpdater/Program.cs:125-134`
  (`File.Create` then write through `GZipStream`). An interrupted run can leave a truncated file. CI checks only
  that the file names appear in the build output (`.github/workflows/ci.yml:51-58`), so a truncated file would
  pass. Suggestion: write to a temporary file in the same folder, read it back to check, and then move it over
  the original.

- **D-05 (medium)**: The stored optimal parameters are not regenerated when the data changes, and their
  comment is out of date. Evidence: `CryptoDashboard.Domain/Simulation/OptimalDefaults.cs:116-126` ("must be
  recalculated when the price history is updated", "last update 2026-11-28, 2,424 to 2,524 days per coin"). The
  data now has 2,425 SOL candles and 2,525 for each other coin. The update workflow has no optimizer step, and
  `CryptoDashboard.Infrastructure.Tests/OptimalDefaultsCoverageTests.cs:12-30` checks only that each coin has an
  entry. Suggestion: a test (or a scheduled job) that recomputes the optimum for each coin and fails when the
  stored values differ, or let the updater regenerate the table.

- **D-06 (medium)**: The data source and the labels do not match. The files are named as USDT pairs, but the updater
  fetches Yahoo "-USD" tickers, and the UI calls the volume "USDT" while the home page says prices are "in USD".
  The endpoint is an unofficial Yahoo chart API. Evidence: `CryptoUpdater/Program.cs:25, 140-144, 153`,
  `Pages/Home.razor:17, 78`, `Pages/CoinDetail.razor:126`, `Pages/Disclaimer.razor:22-29`. Needs verification of
  the Yahoo terms of use and of the volume unit. Suggestion: label pairs as BTC/USD, state the endpoint and the
  volume unit in the disclaimer, and get the terms confirmed.

- **D-07 (medium)**: Circulating supply figures have no date and no source. Evidence:
  `CryptoDashboard.Application/Prices/CirculatingSupply.cs:29-34` (approximate, hand-maintained, "update them when the
  supply changes materially"), `:38-46`, `Pages/MarketCap.razor:94`. Suggestion: add `AsOf` and `Source` to each
  entry, print the date on the market cap page, and flag entries older than a year in a test.

- **D-08 (low)**: A malformed price line fails the whole coin page rather than one row. Evidence:
  `CryptoDashboard.Infrastructure/Prices/PriceHistoryCsv.cs:84-94` (no guards), `EmbeddedPriceHistory.cs:67-69`,
  `CryptoDashboard/wwwroot/index.html:32-36` (generic error banner). Suggestion: a build-time test that parses every
  embedded file (see T-08).

- **D-09 (low)**: The site does not say when the data is stale. A stalled updater leaves the old timestamp and no
  warning. Evidence: `Pages/Home.razor:199-201` (timestamp only), `CryptoUpdater/Program.cs:79-83` (timestamp
  written only when data changes). Suggestion: a notice when the newest candle is more than two days old.

- **D-10 (low)**: The timestamp in `updated.txt` is the start of the run, not the time of the newest candle, and
  the page shows it as "Latest data". Evidence: `CryptoUpdater/Program.cs:58, 81`, `Pages/Home.razor:199-201`.
  Suggestion: label it "Updated at (UTC)" and show the newest candle date next to it.

- **D-11 (low)**: The updater re-fetches the last stored day and the open day on every run, so the same rows are
  rewritten hourly. Evidence: `CryptoUpdater/Program.cs:110-111, 115`. Suggestion: fetch only from the day after
  the last closed candle (see D-01).

### Performance

- **P-01 (medium)**: The auto-optimizer runs 4,026 full simulations on the UI thread in WebAssembly: 2,605 SMA
  pairs and 1,421 RSI sets (counted from the grid definitions). Each evaluation rebuilds the close array and the
  indicators over up to 2,525 candles. Evidence: `CryptoDashboard.Domain/Simulation/StrategyOptimizer.cs:27-59,
  88-98` (yields every 100 evaluations), `TradingStrategies.cs:59-61, 105-106` (the close array is rebuilt on
  each call). Needs verification: the run time has not been measured. Suggestion: measure in Chrome first, then
  cache the close array per coin and the moving averages per period.

- **P-02 (low)**: All six history files are decompressed and parsed on first use, including on the Gemini Nano
  page. The compressed total is about 349 KB. Evidence: `CryptoDashboard.Infrastructure/Prices/EmbeddedPriceHistory.cs:55-73`
  (one lazy load of every coin). Suggestion: measure the start-up time, then load per coin if it matters.

- **P-03 (low)**: The total download size is not tracked. Evidence: `CryptoDashboard/wwwroot/index.html:9-38`
  (framework and Syncfusion assets), `.github/workflows/ci.yml:47-48` (publish with no size report). Needs verification.
  Suggestion: print the size of the published `_framework` files in CI, and set a budget.

- **P-04 (low)**: Each range change or simulator run recreates the chart. Evidence: `Pages/CoinDetail.razor:84`
  (`@key` on the range), `Pages/Simulator.razor:277` (`@key="_runId"`). Suggestion: keep, but measure before changing.

### Security and privacy

- **S-01 (high, latent)**: The HTTP transport reads a bearer token from the public settings file. The field
  `ApiKey` is in `CryptoDashboard/wwwroot/appsettings.json:8`, which is published with the site, and the client sends
  it as a bearer header (`CryptoDashboard.Infrastructure/Assistant/OpenAi/OpenAiChatClient.cs:34-37`). The key is empty
  in the committed file, so nothing is exposed today. The configuration invites a secret that would be public to
  every visitor. The remark in `GeminiNanoSettings.cs:70-73` warns about this, but the code does not enforce it.
  Suggestion: smallest: remove the field from the client settings, or make the deploy fail when it is not empty.
  Larger: call the endpoint through a same-origin proxy that holds the key.

- **S-02 (medium)**: The Syncfusion license key is published in the deployed `appsettings.json`. Evidence:
  `.github/workflows/deploy.yml:31-39` (writes the repository secret into the published file), `ci.yml:23-31`,
  `CryptoDashboard/Program.cs:18-24` (read from configuration). Anyone can read the key from the live site. Whether
  this is allowed under the license terms needs verification. Suggestion: check the terms. If the key must stay
  private, it cannot be in a static site; accept the vendor's model or drop the component.

- **S-03 (medium)**: Analytics starts on the first page load, before any notice. Evidence:
  `CryptoDashboard/wwwroot/index.html:15-20` (tag manager script and the `gtag` helper, with no consent logic),
  the README "Analytics" section (names a report, not the consent). The disclaimer page does not mention analytics.
  Needs verification against the rules that apply to the audience. Suggestion: a short privacy note on the disclaimer
  page, a consent mode, or removing the tag.

- **S-04 (medium)**: A privacy sentence on the Gemini Nano page is true only for the browser transport. The page
  says "It runs on your device, so the questions and prices never leave your browser", without a condition.
  The HTTP transport sends questions to the configured endpoint (`Pages/GeminiNano.razor:20-26`,
  `OpenAiChatClient.cs:29`). Suggestion: make the sentence depend on `ChatModel.RunsInBrowser`, and say what the
  analytics tag records (page views).

- **S-05 (low)**: Raw error text reaches visitors. Evidence: `Components/AssistantChat.razor:78-81` (exception
  message in the chat), `OpenAiChatClient.cs:44-45` (up to 300 characters of the endpoint's response body),
  `BrowserGeminiNanoClient.cs:31, 59, 73`. Suggestion: a short message in the UI, and the detail in the console.

- **S-06 (low)**: A bearer token could travel over plain HTTP to a non-local endpoint. The default is
  `http://localhost:8080/v1` (`GeminiNanoSettings.cs:82-83`), and the client does not check the scheme
  (`OpenAiChatClient.cs:29-37`). Suggestion: refuse non-HTTPS endpoints other than localhost, and say so in the README.

- **S-07 (low)**: No content security policy is set. The page loads a third-party script in `<head>`
  (`index.html:15`). GitHub Pages cannot set response headers, so a meta policy is the only option. Needs
  verification. Suggestion: a meta CSP listing the script hosts, or self-hosting the script.

- **S-08 (low)**: User text is placed in the model transcript without delimiters. Evidence:
  `GeminiNanoPrompt.cs:74` (`User: {message.Content}`). The tools are read-only (`PriceHistoryTools.cs`), so the
  impact is limited. Suggestion: delimit user text in the prompt, and keep the tools read-only.

Good practice, not a finding: the simulator's URL parameters are parsed with fixed formats and checked against
known values (`Pages/Simulator.razor:467-528`, `Services/SimulatorLink.cs`); the browser model keeps questions
local; the site stores nothing persistently; the assistant's tools are read-only.

### Testing and CI

- **T-01 (medium)**: The presentation tests cover helper classes only. The 12 test methods in
  `CryptoDashboard.Presentation.Tests` test chart mapping, price styling, the Gemini configuration binder and the
  simulator link parser, and no page. The logic of `Pages/Simulator.razor:599-713` and
  `Pages/CoinDetail.razor:194-280` (paging, ranges, the optimizer call) is untested. Suggestion: bUnit tests for
  the coin page's range and paging, and for the simulator's run and optimize steps with a fake `IPriceHistory`.

- **T-02 (medium)**: The browser scenarios check navigation and wording, not behaviour. There are 13 scenarios and
  21 generated cases (`Features/*.feature`). None covers a simulator result, the optimizer, the simulator link, coin
  range or paging, the market cap table values, the assistant, or the download state. Suggestion: add scenarios
  for the simulator run and the shared link first, then the market cap values.

- **T-03 (medium)**: No automated accessibility check. The scenario project references MSTest, Reqnroll, the
  testing host and Playwright only (`CryptoDashboard.Scenarios.Tests.csproj`); no accessibility rule set is in the
  repository. Suggestion: run an axe-based rule set on the home, coin, simulator and market cap pages. A .NET option
  is Deque.AxeCore; there is also an axe-core package for Playwright in JavaScript.

- **T-04 (medium)**: Any console error fails a scenario, including errors from third-party resources. Evidence:
  `Support/Hooks.cs:52-60`, `Support/BrowserSession.cs:82-89`, `wwwroot/index.html:15` (external script). A
  blocked or unreachable script could fail the run. Needs verification in an offline run. Suggestion: route
  external hosts to an empty response in the tests, or filter known third-party messages.

- **T-05 (medium)**: The deploy does not wait for the tests. `deploy.yml:3-6` deploys on every push to `main`, and
  `ci.yml:3-7` runs on the same event, with no `needs` or `workflow_run` link. A red `main` can still be published.
  Suggestion: require the CI check on the branch, or move the deploy job into `ci.yml` after the tests.

- **T-06 (medium)**: Price pull requests may not be tested before they merge, and the deploy is started without
  waiting for the merge. The pull request is opened with the default token (`update-prices.yml:53-69`), and the
  workflow's own comment says that pushes and merges made with that token do not trigger other workflows
  (`:71-72`). The deploy is dispatched right after the auto-merge request (`:66-74`). Needs verification against
  the branch protection rules and the Actions history. Suggestion: open the pull request with a GitHub App or a
  token that triggers workflows, or run the data checks inside the update workflow before the merge.

- **T-07 (medium)**: The updater has no tests. `CryptoUpdater/Program.cs` (219 lines, top-level statements) holds
  the merge, parse and rounding logic (`FormatPrice`, `YahooTicker`, `UpdateSymbolAsync`) and no test project
  exists for it in `CryptoDashboard.slnx`. Suggestion: move the logic into a library and test it with recorded
  responses.

- **T-08 (medium)**: The embedded-data tests check the format, not the invariants. `PriceHistoryTests.cs:11-80`
  covers parsing a line, reading lines, the update time and the load order. Nothing checks ascending dates, no
  duplicates, no gaps, High at least Open and Close, Low at most Open and Close, or positive prices. The CI check
  (`ci.yml:51-58`) only searches the build output for file names. I checked continuity and order by hand, and
  they hold today. Suggestion: add these invariant tests over the embedded files, so they stay true.

- **T-09 (low)**: No test covers the "next buy" and "next sell" levels for a coin that the strategy already holds.
  Evidence: `CryptoDashboard.Domain.Tests/TradingSignalsTests.cs:43-103` (levels for flat cases only). Suggestion:
  add the case together with the fix for F-01.

- **T-10 (low)**: The legal copies must match the root files (README), but nothing checks it. Evidence: `README.md`
  (last section), `ci.yml`. The two pairs match today (checked with `diff`). Suggestion: a one-line CI check.

- **T-11 (low)**: The scenarios run on Chromium at the default desktop size only. Evidence:
  `Support/Hooks.cs:25`, `Support/BrowserSession.cs:103-104`. Suggestion: one mobile-viewport scenario for the
  navigation and the dashboard columns.

### Documentation

- **G-01 (medium)**: The README describes the price update as a manual step. The workflow runs hourly, opens a
  pull request, enables auto-merge and dispatches a deploy. Evidence: `README.md` "Updating the prices" section,
  `.github/workflows/update-prices.yml:4-6, 60-74`. Suggestion: describe the schedule, the pull request, the
  auto-merge, the checks that run, and how to stop the job.

- **G-02 (low)**: The README says that re-running the updater "only fetches new days". The updater also re-fetches
  the last stored day and the open day. Evidence: `README.md` (CryptoUpdater section), `CryptoUpdater/Program.cs:12-13,
  110-111, 115`. Suggestion: correct the sentence, and document the open-day behaviour with D-01.

- **G-03 (low)**: The README has no local prerequisites. The SDK version is pinned in `global.json`, the scenario
  tests need the Chromium download (`ci.yml:41-42` installs it), and the Gemini Nano features need desktop Chrome.
  Evidence: `README.md` "Local development" and the "Architecture" test paragraph. Suggestion: list the SDK version,
  the `playwright install chromium` step, and the Chrome requirement.

- **G-04 (medium)**: The disclaimer does not say that the optimal parameters were fitted to past prices. Evidence:
  `Pages/Disclaimer.razor:13-20` (general text), the caveat appears only on the simulator (`Simulator.razor:172-175`).
  Suggestion: a short "Backtests and triggers" section on the disclaimer page.

- **G-05 (low)**: The comment in the optimal defaults has stale numbers: the date and the day counts. Evidence:
  `CryptoDashboard.Domain/Simulation/OptimalDefaults.cs:122`. Suggestion: fix it with the automation in D-05.

- **G-06 (low)**: The Gemini Nano page gives hardware, disk and flag details that depend on the Chrome version.
  Evidence: `Pages/GeminiNano.razor:124-132` (disk "about 22 GB", GPU and CPU thresholds, flag names) and `:152`
  ("may change"). Needs verification against the current Chrome documentation. Suggestion: link to that
  documentation, and keep only the steps the page can check.

- **G-07 (low)**: `Documentation/` holds one review and no index. Evidence: the folder listing (`Documentation/reviews/design-review.md`
  only). Suggestion: an index that links the README sections, this review and the architecture notes, once there are more.

## Counts by severity

Counted from the entries above. The total is the number of entries with an ID.

- high: 4 (D-01, D-02, F-01, S-01)
- medium: 36
- low: 53
- Total: 93 (the list has no `info` items; positive notes are in the security section)

## Prioritised next steps

1. **D-01**: stop presenting the open day as a closed candle, and label it or exclude it (high).
2. **F-01**: show the current position, and stop the "next buy" and "next sell" wording from implying a change that would not happen (high).
3. **D-02**: add a data check before the price pull request merges to `main` (high).
4. **S-01**: remove the bearer key from the public settings, or make the deploy refuse a non-empty value (high, latent).
5. **T-05**: make the deploy wait for the tests (medium).
6. **D-05**: regenerate or test the stored optimal parameters against the current data (medium).
7. **U-03**: show all six coins on the dashboard, or say why three are hidden, and make the counts agree (medium).
8. **S-03**: add a privacy note and a consent choice for the analytics tag, or remove it (medium).
9. **T-02**: add scenarios for the simulator run and the shared link (medium).
10. **A-01**: restore a visible focus outline on form controls, and measure the contrast (medium).
