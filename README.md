# CryptoDashboard

A Blazor WebAssembly dashboard that shows the latest daily prices of a few cryptocurrencies.
The site is static and is deployed to GitHub Pages.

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
