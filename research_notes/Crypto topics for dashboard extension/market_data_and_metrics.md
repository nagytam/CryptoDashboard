# Market data and metrics for a crypto portfolio dashboard

Research state as of 2026-12-24. Items marked UNVERIFIED could not be confirmed against an official page in this session.

## Which metrics do users most commonly expect?

### Takeaway
Price, market cap, volume, and BTC dominance are the core market metrics, and the Fear & Greed Index is the most accessible sentiment indicator. Volatility, drawdown, and correlation are standard portfolio analytics that can be computed client-side from price history. On-chain metrics (active addresses, exchange flows) are not covered by any free API verified here.

### Cited Findings
- Bitcoin dominance is BTC's share of the total crypto market, computed as BTC market cap divided by global crypto market cap — [CoinGecko learn/BTC dominance](https://www.coingecko.com/learn/what-is-btc-dominance); CoinGecko's global endpoint (`/global`) provides total market cap data — [CoinGecko API docs](https://docs.coingecko.com/reference/global-overview)
- Dominance figures differ by tracker because each counts a different coin set. A third-party comparison (unverified) showed CoinGecko 59.36%, CoinMarketCap 60.00%, CoinPaprika 57.21% for the same date. A stablecoin flight can lower BTC.D while the market is fearful — [CoinGecko learn/BTC dominance](https://www.coingecko.com/learn/what-is-btc-dominance) (the stablecoin caveat is reported by a third-party site citing CoinGecko; treat as secondary)
- The Fear & Greed Index runs 0–100 with bands commonly listed as 0–24 Extreme Fear, 25–44 Fear, 45–55 Neutral, 56–75 Greed, 76–100 Extreme Greed; daily history starts February 2018; updated once a day — band definitions from third-party trackers, update frequency from [CoinGlass docs](https://docs.coinglass.com/reference/cryptofear-greedindex); index page: [alternative.me](https://alternative.me/crypto/fear-and-greed-index/)

### Inferences
- A dashboard's baseline metric set should be: holdings value, 24h/7d/30d change, allocation %, market cap, 24h volume, BTC dominance, and the Fear & Greed Index. These are supported by the sources above, but no source here ranks user expectations; this is an inference from what the cited providers expose.

### Gaps
- No source found ranking which metrics users most commonly expect in a portfolio dashboard. Ranking is an inference only.
- Exchange netflow and active-address metrics: no free-tier source verified (see the Glassnode and Blockchain.com sections below).

## Which free APIs offer them, with rate limits and terms?

### Takeaway
CoinGecko's Demo plan is the most complete free option (100 calls/min, 10k credits/mo) but requires attribution. Alternative.me is free and needs no key for Fear & Greed, with attribution. CoinMarketCap's free tier is limited to personal use. CryptoCompare's free tier and Binance public endpoints are usable but their current terms were not verified on official pages. Glassnode's free API access is unclear.

### Cited Findings

**CoinGecko** (official pricing page, [coingecko.com/en/api/pricing](https://www.coingecko.com/en/api/pricing), fetched 2026-12-24):
- Demo: $0/mo, 10k credits/mo, 100 calls/min, daily history 1 year, hourly 3 months; attribution required
- Basic: $35/mo ($29 billed yearly), 100k credits, 300 calls/min, 2 years history; commercial license
- Analyst: $129/mo ($103.2 yearly), 500k credits, 500 calls/min, 13 years history; commercial license
- Lite: $499/mo ($399.2 yearly), 2M credits, 500 calls/min; commercial license
- Pro: $999/mo ($799.2 yearly), 5M credits (up to 15M), 1,000 calls/min; commercial license
- Enterprise: custom; includes redistribution and optional white-labeling
- Overage on Basic through Pro+: $0.0005 per extra call
- Paid plans up to Pro+ must display "Data provided by Coingecko" with a link; redistribution and resale not permitted (same page)
- Demo key header is `x-cg-demo-api-key`; 429 on rate-limit breach; all requests including 4xx/5xx count toward the per-minute limit — [CoinGecko errors and rate limits](https://docs.coingecko.com/docs/errors-and-rate-limits) (via search result; header and counting rule not re-fetched)
- Conflict: older or third-party pages cite Demo at 30 or 50 calls/min; the current official pricing page says 100.

**Alternative.me Fear & Greed** ([alternative.me page](https://alternative.me/crypto/fear-and-greed-index/), fetched 2026-12-24):
- Base URL `https://api.alternative.me/`, endpoint `GET /fng/`
- Parameters: `limit` (default 1; 0 returns all), `format` (json or csv), `date_format` (us, cn, kr, world, or empty for Unix time)
- No API key and no rate limit mentioned on the page
- Terms: acknowledge the source and reference it prominently; "Commercial use is allowed as long as the attribution is given right next to the display of the data"; do not impersonate Alternative.me or build a confusingly similar service

**CoinMarketCap** ([search summary of coinmarketcap.com/api pages](https://coinmarketcap.com/api/faq/); official pricing page fetch redirected and was not completed):
- Free Basic: 15,000 credits/mo, 50 requests/min, historical data excluded from free tier, personal use only (per search results on the FAQ and third-party summaries)
- Credits are consumed one-to-one for successful HTTP 200 responses; error and account endpoints do not count (per search summary); credit cost varies by endpoint and parameters (one source: the same 5,000 assets cost 14,400 credits at limit=5000 vs 36,000 at limit=100)
- Overage billing is an optional setting on paid plans
- Conflicting paid-tier figures: official pricing listing shows Builder $29, Startup $79, Growth $299, Professional $699; a third-party article gives different credit numbers; a CoinMarketCap Academy article gives a different credit ladder. Treat paid-tier numbers as UNVERIFIED.
- Source: [CoinMarketCap pricing](https://coinmarketcap.com/api/pricing) (listing seen via search; not fetched)

**CryptoCompare** (official docs not retrieved; all figures from third-party sources, UNVERIFIED):
- Free tier: personal key, 100,000 calls/mo; heavier endpoints deduct more credits
- Per-second cap of 50 req/s reported by one blog; not confirmed
- Per-IP limits on the free plan (one GitHub issue)
- Covered: price, limited historical OHLCV (7 days minute history, full hour/day history), top lists, coin list, limited news; requires application attribution
- Platform now also served as CoinDesk Data API at `data-api.cryptocompare.com`; legacy host `min-api.cryptocompare.com` — [search summary](https://apis.io/rate-limits/cryptocompare/cryptocompare-rate-limits/)

**Binance public market data** ([General API information](https://developers.binance.com/docs/binance-spot-api-docs/rest-api/general-api-information), fetched 2026-12-24):
- Limits are per IP, not per API key; each route has a weight, heavier endpoints and multi-symbol endpoints weigh more
- Public data (security type NONE) needs no key; recommended base for public-only use is `https://data-api.binance.vision`
- Response header `X-MBX-USED-WEIGHT-(interval)` reports used weight
- 429 on breach; repeated violations lead to a 418 IP ban (2 minutes to 3 days, scaling); `Retry-After` header sent on both
- Exact per-minute weight budget and per-endpoint weights not stated on that page; read `exchangeInfo` `rateLimits` at runtime (UNVERIFIED numeric limit)
- Terms for redistribution of market data: not checked

**Glassnode** (sources conflict):
- Official FAQ: a Standard (free) account accesses Basic (T1) metrics at 24-hour resolution — [FAQ](https://docs.glassnode.com/general-info/faq)
- Official API docs: the Glassnode API is for Professional subscribers; the Advanced tier gets a Light API limited to daily resolution and 50 calls/day (from search summary; not fetched)
- One comparison site says free tier is display-only with no downloads
- Advanced plan about $49/mo billed annually (third-party)
- Tier 1 license terms not confirmed
- Conclusion: free Glassnode API access is UNVERIFIED; treat as not available until confirmed

**Blockchain.com** (docs index fetched; endpoint details not reached):
- Explorer API at `https://www.blockchain.com/explorer/api` redirects to `https://api.blockchain.info/explorer-gateway-kt/openapi.json` (OpenAPI spec not fetched)
- Endpoint list, key requirement, rate limits, and terms: UNVERIFIED

### Inferences
- For a free-first dashboard, CoinGecko Demo (100 calls/min, 10k credits) covers prices, market cap, volume, and global dominance within a 10k/month budget. It requires attribution text and link.
- Fear & Greed can be fetched from alternative.me with no key; it must be displayed with attribution next to the value.
- Binance public endpoints are a no-key option for OHLCV price history used in client-side indicators, but weight budgets must be tracked from the response header.
- Commercial use: CoinGecko Demo is attribution-only; confirm whether a Demo key may back a commercial product before shipping.

### Gaps
- CoinMarketCap official pricing page not retrieved (redirect not followed); paid-tier numbers unresolved.
- CryptoCompare official docs not retrieved; free-tier numbers are third-party only.
- Binance numeric per-minute weight limit not confirmed.
- Glassnode free API access and Tier 1 license terms unresolved.
- Blockchain.com endpoints and limits not verified.
- Public on-chain metrics (active addresses, exchange flows) from a verified free source: none found.

## Which indicators can be computed client-side from price history?

### Takeaway
Volatility, drawdown, correlation, and simple moving averages are straightforward to compute from daily or hourly close series. No source was fetched for the formulas; they are standard definitions and are stated here as inferences.

### Cited Findings
- CoinGecko historical data depth by plan (daily and hourly history limits differ): Demo 1 year daily, Basic 2 years, Analyst 13 years daily — [CoinGecko pricing](https://www.coingecko.com/en/api/pricing)
- CryptoCompare free tier provides limited OHLCV history (7 days of minute data; full hour and day history) — [search summary](https://apis.io/rate-limits/cryptocompare/cryptocompare-rate-limits/) (UNVERIFIED)

### Inferences
- Simple return: r_t = P_t / P_{t-1} - 1.
- Annualized volatility: stdev of log returns times sqrt(365) for crypto (24/7 market); sqrt(252) is not appropriate.
- Maximum drawdown: max over t of (peak to t value / running peak) - 1 on the portfolio value series.
- Correlation: Pearson correlation of daily returns over a common window across holdings.
- Moving averages (SMA, EMA), RSI, and MACD are computable from closes.
- Portfolio value series requires historical holdings (quantity per date), which the app must store or infer from transactions.

### Gaps
- No source fetched for indicator formulas or for conventional annualization factors in crypto; treat as inferences.

## Caveats and unverified items
- All CoinGecko pricing figures are from the official page fetched 2026-12-24. Other providers' figures are from search summaries or third-party sites unless noted.
- Attribution and commercial-use terms for each provider were partly verified (CoinGecko, alternative.me). CoinMarketCap, CryptoCompare, Binance, Glassnode, and Blockchain.com terms need a direct check before production use.
