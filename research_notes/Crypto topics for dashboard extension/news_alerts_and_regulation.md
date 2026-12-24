# News, Alerting, Sentiment and Regulation for a Crypto Dashboard (as of 2026-12-24)

Scope note: figures are from web search and fetched pages. Where a primary page could not be read, the claim is marked as unverified. Regulatory notes are product context, not legal advice.

## 1. Which free news and sentiment APIs are available, and what are their terms?

### Takeaway
CryptoPanic and Alternative.me are the most usable free options for a dashboard. CryptoPanic's free tier has no request cap but a 5 req/s limit and no metadata. Alternative.me's Fear & Greed Index is free and commercial use is allowed with attribution next to the data. CryptoCompare's free news coverage is limited and its limits are only verified through aggregators. CoinGecko's Demo plan is a usable market-data source, but its rate limit is reported inconsistently.

### Cited Findings

**CryptoPanic (news aggregator with community sentiment votes)**
- Free API tier: no cost, no request cap, rate limit 5 requests/second; real-time news with sentiment, but no metadata such as photos and descriptions (Pro adds metadata) — [CryptoPanic developers page, via search snippet](https://cryptopanic.com/developers/api/about)
- Attribution: a "Requires CryptoPanic attribution" / "Powered by CryptoPanic" line at the top of the news feed appears in the feature list, but the search snippet places it after the Pro features, so it may apply only to a paid tier. Unverified — [CryptoPanic developers page](https://cryptopanic.com/developers/api/about)
- Developer token: third-party sources say a free token is obtainable at cryptopanic.com/developers/api; not verified on the official page — [CryptoPanic developers page](https://cryptopanic.com/developers/api/about)
- Paid plan prices: not found.
- Fetch of the official page returned only its title, so the figures above come from a search snippet, not a full read. Verify before relying on them.

**Alternative.me Crypto Fear & Greed Index**
- Commercial use allowed "as long as the attribution is given right next to the display of the data"; attribution must "properly acknowledge the source of the data and prominently reference it" — [alternative.me Fear & Greed page](https://alternative.me/crypto/fear-and-greed-index/) (fetched)
- Endpoint: https://api.alternative.me/fng/ (GET) — [alternative.me Fear & Greed page](https://alternative.me/crypto/fear-and-greed-index/) (fetched)
- Updated once per day — [alternative.me Fear & Greed page](https://alternative.me/crypto/fear-and-greed-index/) (fetched)
- The page lists six data sections but says the Surveys section is "currently paused", leaving five live components (volatility, market momentum/volume, social media, dominance, trends). The Reddit analysis is not yet in the live index — [alternative.me Fear & Greed page](https://alternative.me/crypto/fear-and-greed-index/) (fetched)
- The page says it does not recommend buying, selling or holding any cryptocurrency, and it is an index for display, not advice — [alternative.me Fear & Greed page](https://alternative.me/crypto/fear-and-greed-index/) (fetched)
- Third-party descriptions say no authentication is needed — secondary, not verified against terms.

**CoinGecko (market data, with news not in scope)**
- Demo plan: 10k call credits/month — [CoinGecko pricing page, via search](https://www.coingecko.com/en/api/pricing)
- Rate limit reported inconsistently: 100 calls/min in current docs and API page; 30/min in the pricing comparison table; 50/min in an older doc — [CoinGecko errors and rate limits](https://docs.coingecko.com/docs/errors-and-rate-limits.md), [CoinGecko pricing](https://www.coingecko.com/en/api/pricing.md). Verify on the pricing page.
- Attribution required on the Demo tier — [CoinGecko pricing](https://www.coingecko.com/en/api/pricing.md); keyless endpoints also require attribution per [CoinGecko keyless docs](https://docs.coingecko.com/docs/keyless-public-api.md)
- Terms: [CoinGecko API Terms of Service](https://Coingecko.com/en/api_terms). Last-updated date conflicts: 2 May 2024 on the site vs 5 Sept 2025 in a third-party comparison. Unverified which is current.

**CryptoCompare / CoinDesk Data (news and market data)**
- Aggregator-only figures (not verified on CryptoCompare's own docs): free tier 100,000 monthly credits, ~30 req/s, 60/min, 1,200/hour, 10,000/day, 20,000/month — [apis.io CryptoCompare plans](https://apis.io/plans/cryptocompare/cryptocompare-plans-pricing/) and [apis.io rate limits](https://apis.io/rate-limits/cryptocompare/cryptocompare-rate-limits/)
- One source says the free developer tier covers only limited news, with full news and categories starting at a paid tier — same aggregator sources, unverified.
- Attribution required on the free tier per aggregator; not verified.
- Official CoinDesk support page on free use: [CoinDesk support: do I need to pay for the API](https://support.customer.coindesk.com/hc/en-gb/articles/360011839813-Do-I-need-to-pay-for-the-API-or-can-I-use-it-for-free) — not fetched, so its content is unverified here.

**RSS from major outlets**
- Cointelegraph terms: quoting is allowed under fair use with clear credit to Cointelegraph — [Cointelegraph terms of service](https://cointelegraph.com/terms-of-service). No rule on feeds or republication was found.
- CoinDesk: [Terms of Use](https://coindesk.com/terms/) (effective 14 Nov 2025 per search). Excerpts seen covered only general terms, not syndication.
- Feed URLs (third-party listing, not the publishers' own statements): https://cointelegraph.com/rss and https://www.coindesk.com/arc/outboundfeeds/rss/ — [Feeder knowledge base](https://feeder.co/knowledge-base/rss-content/crypto-news-rss-feeds/)

### Inferences
- A dashboard can safely show CryptoPanic headlines and sentiment votes as links back to the source, with attribution. Full-text or mirrored article content from RSS feeds is likely not permitted under quoting-only terms, so show titles, a short excerpt, and a link.
- The Fear & Greed Index is the lowest-risk sentiment widget: free, attribution is clearly stated, and the rule is unambiguous.
- Because CoinGecko and CryptoCompare limits differ across sources, the app should read limits from its own config and handle HTTP 429.

### Gaps
- CryptoPanic's official plan table, prices and exact attribution wording could not be read (fetch returned only the page title).
- CryptoCompare's official pricing and terms could not be read; all its limits are from aggregators.
- CoinDesk's Terms of Use on syndication and feed reuse was not confirmed.
- No verified data on paid plan prices for any news API.

## 2. Which alert types are most useful, and how are they implemented safely in a web app?

### Takeaway
Useful alert types are price thresholds, percentage moves over a window, and news or sentiment-change triggers. Implement them as stored rules evaluated by the server, with per-rule cooldowns, signed webhooks, backoff on 429s, and throttled outbound notifications. Only vendor documentation was found for this topic, so the design guidance below is consistent across sources but not drawn from a standard.

### Cited Findings
- Stateful alert design: store rules in a database so users can create, edit, pause and delete alerts without a deploy; track each alert's last-fired time and an enabled flag — [Cryptocurrency alerting / vendor guide, via search](https://www.mintlify.com/alternayte/PriceSignal/features/notifications)
- One-time vs recurring alerts: Tatum distinguishes them; alerts move to a TRIGGERED state after firing — [Tatum price change alerts](https://tatum.io/blog/price-change-alerts)
- Webhook authenticity: one price-alert provider sends a timestamp header and HMAC-SHA256 signature so the receiver can verify each payload against a shared secret — [Cryptocurrency Alerting webhook reference](https://cryptocurrencyalerting.com/webhook-reference.html)
- Backoff: one alert API caps requests at 2/second per token, returns HTTP 429, and recommends exponential backoff — [Cryptocurrency Alerting REST API](https://cryptocurrencyalerting.com/rest-api.html)
- Outbound throttling: OneSignal notes a large push send can spike traffic to the app's own servers and offers a per-minute delivery cap via API — [OneSignal throttling docs](https://documentation.onesignal.com/docs/throttling)
- Channel by urgency: vendor guidance suggests SMS or similar for critical levels (stop losses) and push or in-app for less urgent alerts — [Cryptocurrency Alerting FAQ](https://cryptocurrencyalerting.com/faq.html) (secondary)
- CoinGecko offers a webhook event for coin price updates — [CoinGecko webhooks: coin price updated](https://docs.coingecko.com/webhooks/cg-coin-price-updated.md) (not read in full)

### Inferences
- Minimum viable alert set for portfolio users: absolute price above or below a level; percent change over a rolling window (for example 24h); portfolio value crossing a threshold; large sentiment change from the Fear & Greed Index; and news for held assets.
- Safe web-app implementation: evaluate rules on the server on a schedule, not in the browser; use a cooldown per rule to prevent alert storms; sign outgoing webhooks with HMAC and include a timestamp to block replay; validate webhook URLs against SSRF (no private IPs); cap rules per user; and never include secrets or account balances in push or email bodies.
- Not financial advice: alert text should describe the threshold crossed, not recommend a trade.

### Gaps
- No vendor-neutral standard for alert rate limiting or cooldowns was found.
- Not verified: the exact behaviour of the OneSignal throttling API limits and any delivery guarantees for webhooks.

## 3. Sentiment sources and their reliability

### Takeaway
Social-media sentiment is noisy and vulnerable to bots and manipulation. Academic work finds mixed evidence for predictive power and documented bot activity around price events. Treat sentiment as a context indicator, label its source and limits, and do not present it as a signal. No study comparing commercial crypto sentiment vendors was found.

### Cited Findings
- Crypto Twitter network analysis (about 40 million tweets, WEBSCI '24) found a structure of bot activity that can be detected by network methods, and tied sentiment shifts to events such as the FTX collapse — [Kang et al., "Deciphering Crypto Twitter"](https://arxiv.org/pdf/2403.06036)
- A 2019 paper found bots were a significant presence during pump attempts — [Identifying and Analyzing Cryptocurrency Manipulations in Social Media](https://arxiv.org/pdf/1902.03110)
- An NCRI report found that for half of the FTX-listed tokens studied, inauthentic Twitter activity appeared to forecast later price changes; the report does not accuse FTX or Alameda — reported via [CryptoSlate](https://cryptoslate.com/?p=347349) and [Decrypt](https://decrypt.co/151307/twitter-bot-activity-increased-after-ftx-listed-tokens-report-finds?amp=1)
- An Electronic Markets study finds mixed evidence on sentiment's predictive power in crypto trading, with limits from social-media noise — [Electronic Markets, DOI 10.1007/s12525-025-00815-6](https://api.crossref.org/works/10.1007%2FS12525-025-00815-6)
- A companion study analyzed over 28,000 trading signals and found automated signal bots disseminating recommendations — [Electronic Markets, DOI 10.1007/s12525-025-00849-w](https://api.crossref.org/works/10.1007%2FS12525-025-00849-W)
- Social platforms restrict researcher data access; Twitter's API pricing change (reported up to $42,000) affected research — [Decrypt, via search](https://decrypt.co/151307/twitter-bot-activity-increased-after-ftx-listed-tokens-report-finds?amp=1)
- Alternative.me Fear & Greed draws on five live components including social media, and is updated daily — [alternative.me](https://alternative.me/crypto/fear-and-greed-index/) (fetched)

### Inferences
- The Fear & Greed Index is a composite that blends volatility, momentum, social and dominance inputs. It should be shown as a daily reading with its source, not as a predictor.
- CryptoPanic's community votes can be gamed; show them with the vote count and a caveat.
- Sentiment features should be labelled as descriptive, with the methodology linked, to limit misleading users.

### Gaps
- No verified reliability data for commercial sentiment vendors (LunarCrush, Santiment or similar) or their false-positive rates under bot campaigns. Not searched further.
- Pricing and terms for those vendors were not checked.

## 4. Regulatory developments in 2026 that affect portfolio reporting or product features (US, EU MiCA, UK)

### Takeaway
In the EU, MiCA's transitional period ended on 1 July 2026, so firms without a MiCA authorisation must stop serving EU clients. In the UK, the FCA published final cryptoasset rules on 30 June 2026 with commencement on 25 October 2027. In the US, the CLARITY Act failed a Senate cloture vote on 15 September 2026, and the SEC and CFTC are proceeding with rulemaking under existing authority. For a dashboard, the main product implications are about listing or recommending services by unauthorised providers, and disclosures for crypto offerings.

### Cited Findings

**EU (MiCA)**
- ESMA's April 2026 statement confirmed the transitional period expires across the EU on 1 July 2026; unauthorised providers needed wind-down plans by that date — [ESMA statement, via search summary](https://www.esma.europa.eu/sites/default/files/2026-04/ESMA75-113276571-1679_Statement_on_the_end_of_transitional_periods_under_MiCA.pdf). The PDF could not be read in full (fetch returned binary data), so this rests on search summaries.
- After 1 July 2026, firms without a MiCA authorisation cannot serve EU clients; a pending application does not count as authorisation — [Elvinger Hoss](https://elvingerhoss.lu/insights/publications/mica-end-transitional-period-1-july-2026), [CMS](https://cms.law/en/prt/news-information/end-of-the-mica-s-transitional-regime-what-changes-from-july-1st) (secondary, via search)
- Licensed-firm counts vary by source: about 194 (Hogan Lovells, May 2026), about 210, and 244 per ForkLog citing the ESMA register. Expected exits: about 75% of pre-MiCA VASPs, per Hogan Lovells. [Hogan Lovells](https://www.hoganlovells.com/en/publications/as-micas-transitional-periods-expires-europes-crypto-market-faces-a-reckoning), [ForkLog](https://forklog.com/en/news/mica-transitional-period-expires-in-the-eu)
- Member-state deadlines differed before the 1 July 2026 outer limit; Luxembourg's ran to 1 July 2026 — [Elvinger Hoss](https://elvingerhoss.lu/insights/publications/mica-transitional-period-has-come-end-what-comes-next-casps)

**UK (FCA)**
- FCA published final cryptoasset rules on 30 June 2026: PS26/9 (admissions and disclosures, market abuse), PS26/10 (stablecoin issuance), PS26/11 (regulated activities), PS26/12 (prudential), PS26/13 (Handbook application) — [DLA Piper](https://www.dlapiper.com/en-br/insights/publications/2026/07/uk-cryptoassets-and-digital-markets-developments-fca-publishes-final-rules-on-cryptoassets)
- Regime commencement: 25 October 2027. Applications through the FCA's Connect system are open; the FCA page says this was added 30/09/2026 — [FCA new regime page](https://www.fca.org.uk/firms/new-regime-cryptoasset-regulation) (fetched)
- Firms that apply before commencement may keep providing services until the FCA decides — [DLA Piper](https://www.dlapiper.com/en-br/insights/publications/2026/07/uk-cryptoassets-and-digital-markets-developments-fca-publishes-final-rules-on-cryptoassets)
- DeFi: rules apply where there is an identifiable controlling entity — same DLA Piper summary
- Pending: perimeter guidance on regulated activities expected around September 2026 (sources differ on exact timing); a consultation on a six-month transitional deferral for certain A&D cryptoassets — [Lewis Silkin](https://www.lewissilkin.com/insights/2026/07/01/fca-finalises-core-crypto-rules-102n7nu)
- Whether the September 2026 publications appeared was not verified.

**US (SEC and CFTC)**
- The CLARITY Act failed the Senate cloture vote on 15 September 2026 (49-50, short of 60) — [FIA](https://www.fia.org/sites/default/files/2026-11/Digital%20Asset%20Regulation%20Moves%20to%20Agencies%20After%20CLARITY%20Act%20Fails%20in%20Senate%204930-0343-8547.6%20%20%20%2011.12.26.pdf), [Financier Worldwide](https://www.financierworldwide.com/crypto-regulation-after-the-clarity-act-stalls)
- SEC issued the Regulation Crypto Assets proposal in August 2026, aimed at smaller non-registered offerings; Dechert notes it is not a permanent market-structure framework — [Dechert](https://www.dechert.com/knowledge/onpoint/2026/8/absent-clarity--the-sec-charts-its-own-path--for-now-.html), [The Block](https://theblock.co/news/regulation/2026-08-18-sec-proposes-new-crypto-offering-rules-congress-stalls-digital-asset-legislation-412145)
- SEC 2026 agenda lists three crypto items: offerings (RIN 3235-AN38), broker-dealer capital and customer protection (RIN 3235-AN48), crypto market-structure amendments to ATS and exchange rules (RIN 3235-AN49); the agenda's July 2026 target dates were aspirational, and no proposed rule text had been released at that point — [Cryptonews](https://cryptonews.com/news/sec-crypto-regulation-2026-agenda-safe-harbors-ats/), [Financier Worldwide](https://www.financierworldwide.com/crypto-regulation-after-the-clarity-act-stalls)
- CFTC Chairman Michael Selig directed staff in August 2026 to explore codifying a crypto market structure — [Financier Worldwide](https://www.financierworldwide.com/crypto-regulation-after-the-clarity-act-stalls)

### Inferences (product context, not legal advice)
- EU: after 1 July 2026, a dashboard should avoid promoting or routing EU users to unauthorised trading or custody services, and should check that any exchange or broker it links to is MiCA-authorised (ESMA register).
- UK: a dashboard that shows exchange links, stablecoin info, or admissions material should plan for the 2027 regime; no action is needed before commencement beyond disclosures.
- US: portfolio reporting features are less exposed to a single new rule, but offering and broker-dealer rules may affect what a dashboard can say about token sales or trading venues. Track SEC rule texts on sec.gov.
- Portfolio tax reporting (for example import and export of transactions) was outside this research scope.

### Gaps
- MiCA's exact text on marketing communications, white papers and passporting was not read; the ESMA PDF could not be parsed.
- Final SEC rule texts and any September 2026 FCA perimeter publication were not verified.
- The count of licensed CASPs varies by source and date; the ESMA register is the authoritative source and was not queried.
- No legal analysis was done for any specific product feature.

## Sources index
- https://cryptopanic.com/developers/api/about
- https://alternative.me/crypto/fear-and-greed-index/
- https://www.coingecko.com/en/api/pricing
- https://docs.coingecko.com/docs/errors-and-rate-limits.md
- https://apis.io/plans/cryptocompare/cryptocompare-plans-pricing/
- https://apis.io/rate-limits/cryptocompare/cryptocompare-rate-limits/
- https://cointelegraph.com/terms-of-service
- https://coindesk.com/terms/
- https://www.esma.europa.eu/sites/default/files/2026-04/ESMA75-113276571-1679_Statement_on_the_end_of_transitional_periods_under_MiCA.pdf
- https://www.fca.org.uk/firms/new-regime-cryptoasset-regulation
- https://www.dlapiper.com/en-br/insights/publications/2026/07/uk-cryptoassets-and-digital-markets-developments-fca-publishes-final-rules-on-cryptoassets
- https://www.financierworldwide.com/crypto-regulation-after-the-clarity-act-stalls
- https://www.dechert.com/knowledge/onpoint/2026/8/absent-clarity--the-sec-charts-its-own-path--for-now-.html
- https://arxiv.org/pdf/2403.06036
- https://arxiv.org/pdf/1902.03110
- https://api.crossref.org/works/10.1007%2FS12525-025-00815-6
- https://api.crossref.org/works/10.1007%2FS12525-025-00849-W
