# Wallet, Address and On-Chain Explorer Features for a Crypto Dashboard

Reflects the state of sources as found on 2026-12-24. Items marked UNVERIFIED could not be confirmed from a primary source in this pass.

## Which chains and explorers offer free read-only transaction and balance APIs, with what limits?

### Takeaway
Etherscan (V2, one key across EVM chains), Blockstream (Esplora REST, Bitcoin and Liquid) and mempool.space (Bitcoin, incl. fees) offer free, keyless or key-based read-only access suitable for a watch-only dashboard. Free-tier numbers are documented for Etherscan; Blockstream and mempool.space publish no explicit numeric limits on the pages checked. Solscan's free tier limits could not be verified, and its paid plans are the only numbers found.

### Cited Findings
- Etherscan free tier: 3 calls/second, up to 100,000 calls/day, selected chains only; Lite tier: 5 calls/second, up to 100,000 calls/day — [Etherscan rate limits](https://docs.etherscan.io/resources/rate-limits)
- Etherscan's rate-limit page advertises "50+ EVM chains under one key," selecting the chain via `chainid` — [Etherscan rate limits](https://docs.etherscan.io/support/rate-limits)
- Conflicting Etherscan figure: an older V2 / legacy rate-limit page lists the free tier at 5 calls/second and 100,000 calls/day; the newer pages (3/sec) and pricing page were treated as current — [Etherscan V2 rate limits](https://docs.etherscan.io/etherscan-v2/rate-limits) contradicted by [Etherscan rate limits](https://docs.etherscan.io/resources/rate-limits)
- Free-tier daily usage is capped with no overage; exceeding the per-second limit returns an error (token-bucket throttling suggested); free requests may be throttled under high load — [Etherscan rate limits](https://docs.etherscan.io/resources/rate-limits) (search summary; verify on page)
- Blockstream Esplora REST: GET /address/:address returns chain_stats and mempool_stats (tx_count, funded/spent txo count and sum); GET /address/:address/txs returns up to 50 mempool txs then the first 25 confirmed, older confirmed via /txs/chain; GET /address/:address/utxo returns UTXOs with txid, vout, value, status — [Blockstream Esplora API.md](https://github.com/Blockstream/esplora/blob/master/API.md)
- Blockstream amounts are in satoshis; public endpoints (blockstream.info/api, mainnet/testnet/signet and Liquid) need no authentication; Blockstream recommends self-hosting for high-volume production use — [Blockstream Esplora API.md](https://github.com/Blockstream/esplora/blob/master/API.md) (search summary: [Esplora search results](https://raw.githubusercontent.com/Blockstream/esplora/master/API.md))
- Blockstream GET /mempool/recent returns the last 10 mempool entries (txid, fee, vsize, value) — [Blockstream Esplora API.md](https://github.com/Blockstream/esplora/blob/master/API.md)
- mempool.space REST: enforces rate limits, exceeding them returns HTTP 429, repeated violations may lead to a ban; higher limits via enterprise sponsorship; no numeric limit published — [mempool.space REST docs](https://mempool.space/docs/api/rest)
- Solscan Lite plan: $49/month, 20,000,000 monthly compute units, 1,000 requests / 60 seconds; Free and Lite are "limited to personal and research use" under the API terms — [Solscan Lite plan](https://docs.solscan.io/api-access/solscan-api-lite-plan)
- Solscan paid levels: Level 2 $199/mo, 150M CU, 1,000 req/60s; Level 3 $399/mo, 500M CU, 2,000 req/60s; Level 4 $1,099/mo, 1.5B CU, 3,000 req/60s; Enterprise on request — [Solscan Pro levels](https://docs.solscan.io/api-access/solscan-pro-api-levels-and-details)
- Solscan's Lite tier disables all "multi"-endpoints; entities must be queried individually (search summary; verify) — [Solscan Lite plan](https://docs.solscan.io/api-access/solscan-api-lite-plan)
- Unofficial "free unlimited" Solscan scrapers exist; the repo is archived and Solscan protects its domains with Cloudflare challenges. Not recommended — [GitHub free-solscan-api](https://github.com/paoloanzn/free-solscan-api) (search result only)

### Inferences
- A dashboard can cover EVM chains with a single Etherscan V2 key, staying within 3 calls/second and 100,000 calls/day; caching is needed to stay under these limits for many addresses.
- Bitcoin watch-only tracking can run on Blockstream or mempool.space public endpoints without a key; self-hosting an Esplora instance is the scalable option.
- For Solana, the free Solscan tier is not a reliable basis for a product because its numbers are unverified and its terms restrict use to personal and research purposes.

### Gaps
- Blockstream published rate limits: not found on the API.md page fetched; UNVERIFIED.
- Solscan free-tier numeric limits: not found (the Lite page lists no free numbers); UNVERIFIED.
- Etherscan terms of service (commercial use, fair use, attribution): not found on the rate-limit pages; UNVERIFIED. Need to read the Etherscan API terms directly before any commercial use.
- Solana RPC options (public RPC endpoints, providers' free tiers) were not researched in this pass.
- BTC/ETH/Solana watch-only address features on other explorers (e.g. Blockchair, Ankr, Alchemy, Moralis) were not researched in this pass.

## What are the security requirements for a read-only portfolio app?

### Takeaway
Store secrets only in a dedicated store, never hardcode or place them in environment variables where avoidable, apply least privilege and rotation, and keep audit logging and TLS in place. For a watch-only app, the app never needs a seed phrase or private key at all, so the design should refuse to accept them.

### Cited Findings
- Centralize secrets in a dedicated store so lifecycle, access and auditing policies apply uniformly; standardize naming and access patterns if multiple stores are used — [OWASP Secrets Management Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Secrets_Management_Cheat_Sheet.html)
- Never hardcode secrets; "secrets themselves should never be hardcoded using docker ENV or docker ARG commands"; avoid environment variables where feasible because they can leak via process listings, child processes, crash dumps and logs — [OWASP Secrets Management Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Secrets_Management_Cheat_Sheet.html)
- Least privilege: scope access to specific secrets and operations per workload or role; separate administrators of the secrets platform from its consumers — [OWASP Secrets Management Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Secrets_Management_Cheat_Sheet.html)
- Rotation: automate rotation of static credentials and keys, rotate immediately on suspected compromise, prefer short-lived dynamic credentials, use dual-credential rotation where supported — [OWASP Secrets Management Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Secrets_Management_Cheat_Sheet.html)
- Encryption: never send secrets in plaintext; enforce TLS with strict certificate validation; at rest use AES-256-GCM or ChaCha20-Poly1305; do not store keys beside the data they protect — [OWASP Secrets Management Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Secrets_Management_Cheat_Sheet.html)
- Audit logging: record secret access requests, creation, rotation, revocation and policy changes; alert on abnormal access; send logs to one location — [OWASP Secrets Management Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Secrets_Management_Cheat_Sheet.html)
- Break-glass and root credentials for the secrets platform are stored in an independent secondary mechanism or offline and tested routinely — [OWASP Secrets Management Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Secrets_Management_Cheat_Sheet.html)
- Commentary: the OWASP guide is thin on operational detail such as manual rotation at scale; removing reusable secrets from workflows is the stronger strategy (third-party summary) — [Infisical summary of OWASP guide](https://infisical.com/blog/owasp-secrets-management-cheat-sheet)

### Inferences
- For a read-only, watch-only dashboard the main secrets are third-party API keys (Etherscan, Solscan, RPC providers). These belong in a server-side secret store or environment, not in client-side JavaScript or the repo.
- Public explorer endpoints need no secret; the app should still avoid any input field for seed phrases, private keys or wallet signing, and should reject pasted values that look like them.
- Browser code calling mempool.space may hit CORS limits for some endpoints (search summary, UNVERIFIED), so proxying through a backend is a reasonable default.

### Gaps
- No primary source on "read-only API keys" offered by explorers (whether Etherscan or Solscan issue scope-limited keys) was found; UNVERIFIED.
- OWASP cheat sheet section numbering used in the fetch output is from the page; no separate OWASP guidance on crypto wallets was located.
- No vendor documentation on IP allowlisting or key-scoping for these explorers was checked.

## What fee and gas data sources are reliable and free?

### Takeaway
mempool.space exposes free, keyless fee-recommendation endpoints for Bitcoin (recommended, precise, mempool-blocks). For EVM gas, Etherscan's gas oracle sits under the same free-tier limits, but its response fields were not verified in this pass. Blockstream's fee-estimates endpoint gives sat/vB per confirmation target.

### Cited Findings
- mempool.space: GET /api/v1/fees/recommended (suggested fees for new transactions), GET /api/v1/fees/precise (feerates to 3 decimal places, down to 0.1 sat/vB), GET /api/v1/fees/mempool-blocks (projected blocks) — [mempool.space REST docs](https://mempool.space/docs/api/rest)
- mempool.space fee response field names (fastestFee, halfHourFee, hourFee, economyFee, minimumFee) reported by third-party tutorials; NOT confirmed on the official page, which does not document response fields — [mempool.space REST docs](https://mempool.space/docs/api/rest) (field names UNVERIFIED; search summary: [Mintlify mempool API](https://www.mintlify.com/mempool/mempool/api/introduction))
- Blockstream GET /fee-estimates: JSON object keyed by confirmation target in blocks (1–25, 144, 504, 1008) with sat/vB values; e.g. key "1" = 87.882 and "1008" = 1.027 in the example — [Blockstream Esplora API.md](https://github.com/Blockstream/esplora/blob/master/API.md)
- Mempool fee-source comparison pages exist (Spark Money), but are third-party and not used as evidence — [Spark Money fee API comparison](https://www.spark.money/tools/bitcoin-fee-api-provider-comparison)
- Etherscan gas data: the Etherscan V2 API is documented as covering 50+ EVM chains under one key, but a gas-oracle endpoint and its fields were not checked; UNVERIFIED for this pass.

### Inferences
- Bitcoin fee estimation can be done free and keyless from mempool.space or Blockstream; a dashboard can show both and compare.
- EVM gas estimation likely requires either Etherscan's gas oracle (within the free-tier limits) or a public RPC's eth_feeHistory / eth_gasPrice. Verify before committing to a design.

### Gaps
- mempool.space response field names and any numeric rate limit: UNVERIFIED on the official page.
- Etherscan gas oracle endpoint, fields and free-tier availability: not verified.
- Solana fee data (prioritization fees via RPC): not researched.
- Reliability and uptime history of each free fee source: not researched.

## Source conflicts and verification notes
- Etherscan free-tier per-second limit conflicts between pages (3/s newer vs 5/s older). Newer page used; flagged.
- mempool.space field names come only from third-party sources; the official page does not list them.
- One Blockstream fetch timed out (HTTP page via docs.blockstream), so content was taken from the GitHub API.md instead.
