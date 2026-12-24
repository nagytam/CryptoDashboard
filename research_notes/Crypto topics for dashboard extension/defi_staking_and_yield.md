# DeFi, Staking and Yield Position Features for a Portfolio Dashboard

Research state as of 2026-12-24. Tool budget was exceeded slightly (about 17 calls). Several official pages could not be fetched directly (Aave docs 404/redirect, Zapper pricing 403, DeBank pricing not published in retrievable form). Those items are marked UNVERIFIED.

## Which DeFi position types do dashboards track? (commonly tracked)

### Takeaway
Staked assets (native and liquid staking), LP positions (AMM pools), lending/borrowing positions with health factors, and farming/yield positions are the core DeFi categories. Wrapped and bridged tokens are better handled as token balances with asset-identity mapping than as a separate position type.

### Cited Findings
- Lido stETH is a rebasing token: rewards are reflected daily in the stETH balance; stETH can be wrapped to wstETH, which accrues value instead of rebasing — [Lido APR and Rewards Calculator](https://www.lido.fi/how-lido-works/apr-and-rewards-calculator); [Lido API docs](https://docs.lido.fi/integrations/api)
- Lido protocol APR is consensus plus execution rewards to Lido validators measured against total ETH in the protocol; the UI figure is a rolling 7-day moving average — [Lido APR and Rewards Calculator](https://www.lido.fi/how-lido-works/apr-and-rewards-calculator)
- Lido takes a 10% fee on staking rewards, split equally between node operators and the DAO treasury — [Lido](https://lido.fi/?lang=en)
- Lido's stake.lido.fi reward history says APR figures are estimates, not guaranteed — [Lido reward history](https://stake.lido.fi/rewards)
- Solana validator APY is available from dedicated APIs (Staking Rewards, Tatum, Blockdaemon getyields) and from on-chain RPC (Helius getInflationReward) — [Blockdaemon getyields Solana](https://docs.blockdaemon.com/reference/getyields-solana.md); [Staking Rewards Solana methodology](https://docs.stakingrewards.com/staking-data/methodologies/solana-srb); [Helius getInflationReward](https://www.helius.dev/docs/api-reference/rpc/http/getinflationreward.md)
- Jito publishes a Validator API with stake-pool TVL, APY and MEV rewards aggregates — [Jito stake pool API](https://www.jito.network/docs/jitosol/jitosol-liquid-staking/for-developers/stake-pool-api/)
- Staking Rewards reports a per-validator Solana reward rate that includes both inflation and Jito MEV tip components — [Staking Rewards Solana methodology](https://docs.stakingrewards.com/staking-data/methodologies/solana-srb)

### Inferences
- The minimum useful set of DeFi position types is: native/liquid staking, LP positions, lending/borrowing positions, and yield-farm stakes (LP tokens staked in farms). Wrapped/bridged assets need canonical-asset mapping (e.g. stETH vs wstETH, bridged vs native USDC) so values are not double-counted.
- Staking APR should be labeled as an estimate with the source and averaging window (e.g. Lido 7-day SMA), since sources differ.

### Gaps
- No source found listing which position types are "most commonly" tracked by competing dashboards (Zapper, DeBank, Zerion, Debank) with usage data. Ranking above is an inference from protocol categories, not a measured market survey.
- Yield farming (Curve gauges, Convex, Pendle) and wrapped/bridged asset handling were not researched in depth.

---

## Which free APIs provide TVL, APY and position data, and under what terms?

### Takeaway
DeFi Llama is the main free source for TVL and pool APY, but its yields endpoints are now marked deprecated on the free host and point to a Pro API path. Per-wallet position data (what a user holds in which protocol) is not in DeFi Llama and comes from aggregator APIs with paid or credit-based terms.

### Cited Findings
- DeFi Llama free TVL endpoints (no auth), base `https://api.llama.fi`: `/protocols`, `/protocol/{protocol}`, `/v2/historicalChainTvl`, `/v2/historicalChainTvl/{chain}`, `/tvl/{protocol}`, `/v2/chains` — [DeFi Llama API docs (llms.txt)](https://api-docs.defillama.com/llms.txt)
- DeFi Llama free yields endpoints on `https://yields.llama.fi`: `/pools` (latest APY/TVL for all pools) and `/chart/{pool}` (historical APY/TVL for one pool); both are marked deprecated on the free host — [DeFi Llama API docs (llms.txt)](https://api-docs.defillama.com/llms.txt)
- Pro replacements: `https://pro-api.llama.fi` with `x-api-key` header; paths become `/yields/v1/pools` and `/yields/v1/chart/{pool}`; the Pro plan is listed at $300/month. A 429 on a free host means move to pro; a 402 means the endpoint requires pro — [DeFi Llama API docs (llms.txt)](https://api-docs.defillama.com/llms.txt)
- Free endpoints have "Standard" rate limits with no published numbers; Pro has "Higher" limits, also without numbers — [DeFi Llama API docs (llms.txt)](https://api-docs.defillama.com/llms.txt)
- DeFi Llama's yields page states the yields API moves to new endpoints on Nov 13, 2026, which is before today's date. Whether the old path still responds was not verified — [DefiLlama Yields overview](https://defillama.com/yields/overview) (found via search snippet only)
- Lido official APIs: 7-day SMA endpoint `eth-api.lido.fi/v1/protocol/steth/apr/sma` and latest value `/apr/last`; read-only; Hoodi testnet equivalents exist — [Lido API docs](https://docs.lido.fi/integrations/api) (found via search snippet; endpoint paths not directly fetched)
- Zapper: credit-based API. Official docs describe per-call credit cost, 5,000 free starter credits for new users, and a ToS warning that creating multiple keys to farm free credits is prohibited. The API Terms of Use were last updated 05/28/2025 and are subject to change at Zapper's sole discretion — [Zapper API pricing](https://protocol.zapper.xyz/docs/api/pricing) (search snippet; direct fetch returned 403); [Zapper terms](https://protocol.zapper.xyz/terms)
- A third-party tracker (ComparEdge) describes Zapper pricing as $5 per 1,500 queries plus flat plans at $89 and $399/month. This conflicts with Zapper's own credit model — [ComparEdge Zapper pricing](https://comparedge.com/tools/zapper/pricing). Treat as UNVERIFIED.
- DeBank Cloud Open API: access key obtained by registering on DeBank Cloud; Pro Plan request cap of 100 requests/second; higher limits by contacting hello.cloud@debank.com; DeBank commits to announcing pricing or terms changes at least 3 months in advance — [DeBank Open API](https://docs.cloud.debank.com/en/readme/open-api)
- DeBank Cloud API is priced by compute units with volume discounts at $100,000 and $1,000,000 of spend; the Cloud API is described as custom-priced. Source is a third-party comparison site, so UNVERIFIED — [ComparEdge DeBank pricing](https://comparedge.com/tools/debank/pricing)
- The Graph hosted service was shut down on June 12, 2024. Queries on The Graph Network are paid (GRT or fiat); a free query plan existed for a limited time. One forum post reports about $300/month for its query volume (anecdotal) — [The Graph Sunrise FAQ](https://thegraph.com/docs/en/sunrise); [Alchemy notice](https://www.alchemy.com/blog/sunsetting-the-graphs-hosted-service); [BlockEden forum](https://blockeden.xyz/forum/t/the-graph-hosted-service-is-gone-what-now-for-dapp-developers-who-relied-on-free-indexing/573)

### Inferences
- Use DeFi Llama Pro (or the free `/protocols` and `/v2/chains` endpoints for TVL) for protocol-level data; budget $300/month for Pro yields if the dashboard needs pool APY.
- For wallet-level DeFi positions, aggregators (Zapper, DeBank) are the practical route, but both have usage-based pricing and terms that can change. Build an adapter layer so the provider can be swapped.
- Subgraphs on The Graph Network require GRT or fiat payment per query; for a personal dashboard, direct protocol RPC reads may be cheaper.

### Gaps
- No verified current pricing for Zapper or DeBank from first-party sources. Zapper pricing page returned 403; DeBank's pricing page was not retrievable.
- DeFi Llama Nov 13, 2026 migration: could not confirm whether the free `/pools` path still responds today.
- Lido endpoint paths were taken from search snippets, not a direct fetch.
- No verified rate limits for Solana APIs (Blockdaemon, Tatum, Staking Rewards, Jito); pricing not checked.
- Not verified: Ethereum-side Aave, Uniswap, Curve subgraph schemas on The Graph Network.

---

## How impermanent loss and health factor are computed

### Takeaway
Impermanent loss for a 50/50 constant-product (Uniswap v2 style) pool is IL(r) = 2√r/(1+r) − 1, where r is the price ratio change; it excludes fees. Aave v3 health factor = (total collateral value × weighted average liquidation threshold) ÷ total borrow value; below 1 the position is liquidatable.

### Cited Findings
- Uniswap v2 IL: with constant product x·y = k and r the ratio of new to old price, IL = 2√r/(1+r) − 1, which neglects trading fees — [Uniswap Developers: Understanding Returns](https://developers.uniswap.org/docs/protocols/v2/concepts/understanding-returns)
- Sample values from the same Uniswap doc: 2x price change ≈ 5.7% loss vs holding; 3x ≈ 13.4%; 4x ≈ 20.0%. Recomputed 2x and 4x values match the formula — [Uniswap Developers: Understanding Returns](https://developers.uniswap.org/docs/protocols/v2/concepts/understanding-returns)
- IL becomes realized (permanent) when the LP withdraws at the new price — [arXiv 2112.07386](https://arxiv.org/pdf/2112.07386)
- Uniswap v3 concentrated liquidity: IL grows faster with concentrated liquidity; standard range IL formulas exclude out-of-range loss, which needs separate treatment. A 2021 study (Loesch et al.) reports around 50% of positions losing money, per a secondary description; the 2022 paper critiques that study — [arXiv 2205.08904 (Risks and Returns of Uniswap V3 LPs)](https://arxiv.org/pdf/2205.08904.pdf)
- Aave v3 health factor: (total collateral value × weighted average liquidation threshold) ÷ total borrow value; a position is liquidatable when the value falls below 1 — [Aave Help: Health Factor](https://aave.com/help/borrowing/liquidations)
- Aave worked example (secondary source): $10,000 ETH at 80% liquidation threshold against $6,000 borrowed gives HF = 1.333 — [Cyfrin Aave v3 course](https://updraft.cyfrin.io/courses/aave-v3/contract-architecture/health-factor) (secondary)
- Aave health factor is only calculated when a user has at least one active borrow; otherwise it is null — [Aave Developer docs](https://docs.aave.com/developers/guides/liquidations) (per search snippet; not directly fetched)
- Aave v1/v2 glossary defined health factor as total collateral × liquidation threshold over borrowed principal, with <1 meaning liquidatable — [Aave v2 glossary](https://docs.aave.com/developers/v/2.0/glossary) (search snippet)

### Inferences
- For a dashboard, IL should be shown in two parts: a "holding vs LP value" comparison that includes fees separately, and a note that v3 IL is range-dependent. Showing a single IL % without the entry price ratio and range is misleading.
- Health factor should be recomputed from current oracle prices and each reserve's liquidation threshold (which differs per asset and can change by governance). Display the threshold used and the liquidation price rather than HF alone.
- Health factor differs by protocol version (Aave v2 vs v3 wording is the same idea, but parameters and eMode differ). Implement per-protocol formulas.

### Gaps
- Aave developer docs (docs.aave.com and aave.com/docs liquidation guide) could not be fetched (404 and redirect); exact wording of V3 formula and null-HF rule is from search snippets and a help page.
- Uniswap v3 IL formula for an in-range position (with the tick-based sqrt-price math) was not retrieved from a primary source.
- Curve, Balancer weighted pools and Aave eMode formulas were not researched.

---

## Overall gaps and reliability notes
- Several primary sources were blocked or moved (Aave docs, Zapper pricing, DeBank pricing). Pricing for all aggregators is UNVERIFIED.
- The DeFi Llama yields endpoint deprecation and Nov 13, 2026 migration date needs confirmation against the live docs before implementation.
- Yield-farming APY methodology (incentive tokens, compounding), LP token valuation, and bridged-asset canonical mapping were not researched.
- Free-tier rate limits for DeFi Llama, Zapper, DeBank and Solana providers have no verified numeric values.
