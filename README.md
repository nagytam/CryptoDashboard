# CryptoDashboard

A Blazor WebAssembly dashboard that shows the latest daily prices of a few cryptocurrencies.
The site is static and is deployed to GitHub Pages: **https://nagytam.github.io/CryptoDashboard/**

## Projects

- `CryptoDashboard/` – the Blazor WebAssembly app. It embeds the price history files from
  `CryptoDashboard/Data/` at build time and displays the latest prices.
- `CryptoUpdater/` – a console app that downloads daily candles from the Binance public API
  and writes one history file per coin (`Data/BTCUSDT.txt`, ...). Re-running it only fetches
  new days.

## Updating the prices

```bash
dotnet run --project CryptoUpdater
```

Run it from the repository root. Then commit the changed files in `CryptoDashboard/Data/`;
pushing to `main` triggers the deployment.

Options: `--output <dir>` (default `CryptoDashboard/Data`), `--start <yyyy-MM-dd>` (first day
for new files, default `2020-01-01`).

## Asking the assistant

The dashboard has an "Ask about the prices" chat below the table (Syncfusion AI AssistView). By default
it runs **Gemini Nano inside the browser**, through Chrome's built-in Prompt API. Chrome downloads the
model once, from a button on the panel; it needs desktop Chrome with the built-in AI available.

The browser client speaks the OpenAI chat shape (messages and tools in, a message with optional
`tool_calls` out). The model calls tools that read the embedded price history: `list_coins`,
`get_latest_price`, `get_price_change` and `get_price_range`. Gemini Nano has no native function calling,
so the tools are described in the prompt and the tool calls are read back from its JSON reply.

Settings are in the `GeminiNano` section of `CryptoDashboard/wwwroot/appsettings.json`:

- `Transport` – `Browser` (Gemini Nano in this browser, the default) or `Http`.
- `Endpoint`, `ApiKey`, `Model` – used only with `Http`: an OpenAI-compatible server
  (`POST {Endpoint}/chat/completions`). It must allow cross-origin requests and support function calling.
  The file is public, so keep real keys out of it.
- `Temperature`, `MaxToolRounds` – passed to the HTTP endpoint and used by both transports.

## Local development

```bash
dotnet run --project CryptoDashboard
```

## Deployment

`.github/workflows/deploy.yml` publishes the app and deploys it to GitHub Pages on every push
to `main`. In the repository settings, set **Pages → Source** to **GitHub Actions**.

## License

CryptoDashboard is released under the MIT License (see `LICENSE`). Third-party components,
including Syncfusion Essential Studio (under its own license agreement), are listed in
`THIRD-PARTY-NOTICES.txt`. Both files are also published with the site under `legal/`, and the
disclaimer page links to them.

The `wwwroot/legal/` copies of `LICENSE` and `THIRD-PARTY-NOTICES.txt` must be kept identical to
the root files.
