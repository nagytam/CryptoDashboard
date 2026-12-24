# Crypto Portfolio Tracking, Cost-Basis and Tax Reporting Features

Scope: facts for product features in a crypto dashboard. This is research for product design, not tax advice. Nothing here should be relied on for a filing; users need a qualified tax professional for their own position. Status reflects sources reachable on 2026-12-24. Primary IRS pages available in this session are the Form 8949 instructions (tax year 2025 edition, page reviewed 30-Apr-2026) and the Form 1099-DA instructions. The 2026 Form 1040 digital-asset question wording and the 2026 Form 8949 changes could not be verified.

## 1. Cost-basis methods

### Takeaway
US rules for digital assets are wallet/account-based after the 2025 transition. Specific identification is the only method that lets a user choose lots; FIFO is the fallback when lots are not identified. The UK uses pooling (Section 104) with same-day and 30-day matching rules. Dashboards need to support lot-level tracking per wallet/account plus a pooled view for the UK.

### Cited Findings
- Digital assets are property and the cost basis includes acquisition costs such as transaction fees, commissions and transfer taxes — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- Guidance cited by the Form 8949 instructions: Notice 2014-21, as modified by Notice 2023-34, and the IRS virtual currency FAQs — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- Form 8949 instructions say that for stock or digital assets bought on different dates, one sale may be reported on one row with "VARIOUS" in column (b), but short-term and long-term gains must still be split across Parts I and II — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- Average basis in the Form 8949 instructions is described for identical shares held with a custodian or agent (mutual fund or DRP shares), citing Treas. Reg. 1.1012-1(e) and Pub. 550 — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949). The instructions do not state average cost as a digital-asset method.
- The Form 8949 instructions do not themselves state the FIFO default or the specific-identification rules; they refer to Pub. 550 and the Schedule D instructions — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- Universal (pooled across all wallets) accounting was made impermissible by the final broker-reporting regulations (T.D. 10000); Rev. Proc. 2024-28 gave transition relief — [The Tax Adviser](https://www.thetaxadviser.com/news/2024/oct/universal-accounting-for-digital-assets-concludes-but-safe-harbor-available.html)
- Rev. Proc. 2024-28 allows a one-time reasonable allocation of unused basis to the digital-asset units held in each wallet or account as of January 1, 2025, by specific-unit or global allocation. Conditions reported by the same article: the wallet must hold the same number of remaining units as the unused-basis units; the units must be the same type of asset; both must be capital assets; allocation is "irrevocable"; records must cover per-account totals, each unit's original basis and acquisition date. Primary PDF at [IRS Rev. Proc. 2024-28](https://irs.gov/pub/irs-drop/rp-24-28.pdf) (its text could not be extracted in this session, so these conditions are verified only through the secondary article) — [The Tax Adviser](https://www.thetaxadviser.com/news/2024/oct/universal-accounting-for-digital-assets-concludes-but-safe-harbor-available.html)
- Secondary sources say the allocation generally had to be completed by January 1, 2025; the article's author notes possible extra time for specific-unit allocation without later transactions — [The Tax Adviser](https://www.thetaxadviser.com/news/2024/oct/universal-accounting-for-digital-assets-concludes-but-safe-harbor-available.html). This deadline reading is secondary and should be checked against the revenue procedure.
- Secondary summaries say specific identification is allowed if units can be documented, and FIFO applies otherwise, per wallet/exchange under Rev. Proc. 2024-28 — [filetax.com summary](https://filetax.com/tax-situation/bought-or-sold-crypto/form-8949-crypto) (not verified against the Rev. Proc.)
- HMRC (individuals): each token type has its own Section 104 pool; pooled cost rises and falls with acquisitions and disposals; individuals must record amount spent per token type and the pooled allowable cost — [HMRC CRYPTO22200](https://www.gov.uk/hmrc-internal-manuals/cryptoassets-manual/crypto22200)
- HMRC matching order: (1) same-day rule (TCGA1992/S105), where same-type acquisitions and disposals on one day by the same person in the same capacity are treated as one acquisition and one disposal; (2) 30-day rule (TCGA1992/S106A), where acquisitions within 30 days after a disposal are matched to that disposal, earliest-disposal first; (3) Section 104 pool for the remainder — [HMRC CRYPTO22200](https://www.gov.uk/hmrc-internal-manuals/cryptoassets-manual/crypto22200)
- HMRC: NFTs are "separately identifiable" and not pooled — [HMRC CRYPTO22200](https://www.gov.uk/hmrc-internal-manuals/cryptoassets-manual/crypto22200)
- HMRC companies: same-day acquisitions are matched before the existing pool — [HMRC CRYPTO41350](https://gov.uk/hmrc-internal-manuals/cryptoassets-manual/crypto41350) (page surfaced in search only; not fetched)
- Koinly's UK guide says the 30-day rule is in TCGA92/S106A(5) and (5A) — [Koinly UK share pooling guide](https://koinly.io/blog/calculating-crypto-taxes-uk-share-pooling/) (secondary)

### Inferences
- Dashboard lot engine needs: per-wallet/per-account lot ledgers (for post-2025 US), a specific-identification selector, a FIFO fallback, and a pooled Section 104 engine plus same-day/30-day matching for UK users. Universal cross-wallet pooling should not be offered as a US default.
- Users must choose a jurisdiction setting because the matching rules differ.
- A "what-if" view for HIFO/LIFO is a product choice, not a legal default: this research did not verify that LIFO or HIFO are allowed for digital assets under US rules; they are treated as available only where specific identification is documented.

### Gaps
- Could not extract text of Rev. Proc. 2024-28 PDF (binary-only response). Section numbers, deadline wording and irrevocability are unverified from the primary source.
- Could not confirm the exact FIFO default and specific-identification documentation requirement from primary text in this session. The commonly cited rule (FIFO when lots are not specifically identified; identification made at time of sale/transfer) is from general knowledge and should be checked in Pub. 550 and Treas. Reg. 1.1012-1(c).
- Could not verify the current treatment of average cost for digital assets under US law.
- The filetax.com claim about per-wallet FIFO/specific ID is unconfirmed.

## 2. Realized and unrealized gain

### Takeaway
Realized gain = proceeds minus basis on disposal; unrealized = market value minus remaining basis. US Form 8949 splits by holding period (short-term vs long-term) and by basis-reporting status.

### Cited Findings
- Form 8949 column (h) = column (d) minus column (e), adjusted by column (g) — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- Column (d) proceeds come from Form 1099-B, 1099-DA or 1099-S; if none is issued, net proceeds after selling expenses — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- Column (e) basis: for covered securities, the basis shown on the broker form — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- Reporting boxes for digital assets: G/H/I for short-term, J/K/L for long-term; C and F are not used for digital assets — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- Basis reporting codes: Box A/G (basis reported to IRS), B/H (basis not reported or wrong; enter correct basis), C/I (no 1099 received); code B for incorrect basis with a basis-adjustment worksheet — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- Column (f) code letters are entered in alphabetical order with no separators (e.g., "BOQ") — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- Column (a) for digital assets: full name or abbreviated symbol, exact units disposed of, and sale transaction ID if available — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- Column (b) date acquired; column (c) date sold — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- Form 1099-DA box list (2026 and later): 1a asset code (DTIF), 1b name, 1c units to 18 decimals, 1d date acquired, 1e date sold, 1f gross proceeds reduced by transaction costs, 1g cost basis, 1h accrued market discount, 1i wash sale loss disallowed, 2 basis-reported checkbox, 3a reported gross/net, 6 gain/loss short/long, 9 noncovered checkbox, 12a–12b units transferred in and transfer-in date — [IRS Form 1099-DA instructions](https://www.irs.gov/instructions/i1099da)
- Under 1099-DA instructions, transferred-in units are treated as noncovered securities; if no acquisition information is used, they are treated as acquired on the transfer date — [IRS Form 1099-DA instructions](https://www.irs.gov/instructions/i1099da)
- Gross proceeds reporting is mandatory for all digital assets for 2026 and later; basis reporting is mandatory for covered securities and voluntary for noncovered — [IRS digital assets / 1099-DA FAQs](https://www.irs.gov/filing/digital-assets) (search summary; not fetched in full)

### Inferences
- Dashboard should store fields matching 1099-DA and 8949 (units, dates, proceeds, basis, adjustment code, covered flag) so exports can be reconciled to a broker's form.
- Unrealized gain is not a tax concept in the US; present it separately from realized figures.
- Wash-sale columns apply to 1099-DA reporting; a dashboard should flag but not compute wash sales unless the rules are verified for each jurisdiction.

### Gaps
- Could not verify whether US wash-sale rules currently apply to digital assets. The 1099-DA form has a wash-sale field, but the rule's scope for crypto was not confirmed from primary text in this session.

## 3. Transaction import and export formats

### Takeaway
No single standard exists. Practical formats are: CSV (vendor-specific templates), IRS Form 8949 line fields (for output), and legacy finance formats (OFX, QIF). Each tax tool has its own universal template, and header names matter.

### Cited Findings
- Koinly universal template required fields: Date, Sent Amount, Sent Currency, Received Amount, Received Currency; Koinly uses Price and Amount to calculate a missing column — [Koinly support](https://support.koinly.io/en/articles/9885319-how-to-modify-csv-files-to-import-them-to-koinly) (search summary only)
- Koinly trade template: Koinly Date, Pair, Side, Amount, Total required; Fee Amount, Fee Currency, Order ID, Trade ID optional — [Koinly support](https://support.koinly.io/en/articles/9489976-how-to-create-a-custom-csv-file-with-your-data) (search summary only)
- Koinly CSV imports can fail when headers and data types do not match the template — [Koinly community/feedback](https://feedback.koinly.io/apicsv-issues-public/p/cointracker-csv-cant-import-keeps-asking-to-select-format) (search summary only)
- CoinLedger universal manual template columns (11, in order): Date (UTC), Platform (optional), Asset Sent, Amount Sent, Asset Received, Amount Received, Fee Currency (optional), Fee Amount (optional), Type, Description (optional), TxHash (optional). Optional columns must still appear in the header — [CoinLedger template guide](https://help.coinledger.io/en/articles/6028758-universal-manual-import-template-guide)
- CoinLedger date format: mm/dd/yyyy hh:mm:ss or yyyy-mm-dd hh:mm:ss, all in UTC; time portion optional but recommended — [CoinLedger template guide](https://help.coinledger.io/en/articles/6028758-universal-manual-import-template-guide)
- CoinLedger transaction types: Trade; Incoming (Income, Interest, Mining, Staking, Hard Fork, Airdrop, Gift Received, Native Unstake, Deposit); Outgoing (Gift Sent, Casualty Loss, Theft Loss, Investment Loss, Interest Payment, Merchant Payment, Native Stake, Withdrawal); Add/Remove Liquidity; Bankruptcy Recovery/Liquidation; Margin Gain; Fee — [CoinLedger template guide](https://help.coinledger.io/en/articles/6028758-universal-manual-import-template-guide)
- CoinLedger has no "Transfer" type: self-transfers are entered as Deposit/Withdrawal and treated as non-taxable. Matching uses timestamp, amount, asset and TxHash; there is no network or address column — [CoinLedger template guide](https://help.coinledger.io/en/articles/6028758-universal-manual-import-template-guide)
- CoinLedger fee rules: fees as positive numbers; can use a different currency; leave blank if the exchange already netted the fee — [CoinLedger template guide](https://help.coinledger.io/en/articles/6028758-universal-manual-import-template-guide)
- Form 8949 field list (for exports): (a) description, (b) date acquired, (c) date sold, (d) proceeds, (e) basis, (f) code, (g) adjustment, (h) gain/loss — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- QIF: plain-text format; each entry ends with a type indicator and the `^` terminator; split transactions use S (category), $ (split amount), E (split memo), and the $ values should sum to the T field — [mnybank QIF spec](https://mnybank.sourceforge.net/Specs_Qif.html), [GnuCash QIF introduction](https://code.gnucash.org/website/docs/v1.6/C/x3986.html). QIF has no field for transaction currency — [Wikipedia QIF](https://en.wikipedia.org/wiki/Quicken_Interchange_Format)
- OFX: XML-based version 2.1.1 (released 1997 by CheckFree, Intuit, Microsoft) — [PRONOM / National Archives](https://www.nationalarchives.gov.uk/PRONOM/fmt/307). Current spec is OFX 2.2 (FDX) — [FDX OFX 2.2 PDF](https://financialdataexchange.org/wp-content/uploads/2025/12/OFX-2.2.pdf). QFX is Intuit's OFX variant with extra fields for institutions — [Wikipedia QFX](https://en.wikipedia.org/wiki/QFX_(file_format))
- OFX STMTTRN transaction element reference (OFX 1.03 section 11.4.2.3.1), as cited by a parser project — [Haskell ofx docs](https://hackage.haskell.org/package/ofx/docs/Data-OFX.html)

### Inferences
- A dashboard's own import schema should be a superset of CoinLedger/Koinly-style columns: date (UTC), platform, sent asset/amount, received asset/amount, fee asset/amount, type, tx hash, and description. Use a tx hash as the primary key for transfer matching.
- Export options worth offering: 8949-style CSV (columns a–h), a generic CSV, and QIF/OFX for personal-finance tools (these carry no crypto lot semantics, so they are for portfolio history only).
- Import should accept the Koinly and CoinLedger templates by mapping headers rather than fixed positions.
- OFX/QIF do not carry crypto lot or basis data in standard fields; any such export would need custom memo fields and should be labelled as non-standard.

### Gaps
- Could not fetch the full Koinly template column list or CoinTracker's template (CoinTracker support page returned HTTP 403). CoinTracker field names and transaction types are unverified.
- Could not extract the OFX 2.1.1 or 2.2 spec text; the OFX field list (e.g., STMTTRN child elements) is unverified here beyond the parser citation.
- Could not extract a complete QIF field table (date D, payee P, memo M, amount T, cleared C, and so on are general knowledge, not verified in this session).

## 4. Common jurisdictions (high level)

### Takeaway
US: specific identification or FIFO, wallet-by-wallet after 2025 transition. UK: pooled, with same-day and 30-day rules. Other jurisdictions were not researched in this session.

### Cited Findings
- US individuals must answer a yes/no digital-asset question on Form 1040 and related returns; the IRS says check No only if no digital assets were owned — [IRS digital assets page](https://www.irs.gov/digitalassets) (search summary only)
- Broker reporting on Form 1099-DA applies to transactions on or after January 1, 2025 — [IRS 1099-DA / broker reporting FAQs](https://www.irs.gov/filing/frequently-asked-questions-about-broker-reporting) (search summary)
- For tax year 2026, if Form 1099-S is required, the reporting person must report digital asset consideration when it knows or ordinarily would know the seller received digital assets — [IRS broker reporting FAQs](https://www.irs.gov/filing/frequently-asked-questions-about-broker-reporting) (search summary; 2026 wording not verified)
- UK: CGT applies on disposal; same-day, 30-day and Section 104 rules as above — [HMRC CRYPTO22200](https://www.gov.uk/hmrc-internal-manuals/cryptoassets-manual/crypto22200)

### Gaps
- Other jurisdictions (EU, Australia, Canada, etc.) were not researched and are not covered here.
- The 2026 wording of the Form 1040 digital-asset question could not be confirmed (a third-party blog said to check it against the final form).

## 5. Staking rewards and transfers (avoiding double counting)

### Takeaway
Staking rewards are income at fair market value when the taxpayer gains dominion and control, and they must not be counted again on disposal as basis-free gain. Wallet-to-wallet transfers are non-taxable if they are self-transfers and the dashboard matches both legs. Matching by tx hash is the main way to avoid double counting.

### Cited Findings
- Rev. Rul. 2023-14: cash-method taxpayers include the fair market value of staking rewards in gross income in the year they gain dominion and control (first date they can dispose of the units) — [EY Global Tax News](https://taxnews.ey.com/news/2023-1388). Revenue ruling is administrative guidance, not binding precedent — same source; litigation was pending (Jarrett v. United States, 6th Cir.) — same source
- Rev. Rul. 2023-14 does not address the character of the income, nor whether rewards are newly created or reallocated from a pool — [Tax Adviser summary](https://www.thetaxadviser.com/news/2023/aug/proof-of-stake-validation-rewards-are-income-in-tax-year-received.html) (search summary)
- Notice 2014-21 applied a similar fair-market-value-on-receipt approach to mining — [Tax Adviser summary](https://www.thetaxadviser.com/news/2023/aug/proof-of-stake-validation-rewards-are-income-in-tax-year-received.html) (search summary)
- Form 1099-DA instructions: "Do not report rewards and staking payments on Form 1099-DA" — [IRS Form 1099-DA instructions](https://www.irs.gov/instructions/i1099da)
- Under Notice 2024-57, brokers need not report staking transactions (also wrapping, LP, lending, short sales), but this does not apply to rewards or other compensation earned in them — [IRS Form 1099-DA instructions](https://www.irs.gov/instructions/i1099da)
- Form 8949 example 5 covers crypto-to-crypto exchange; example 6 covers digital assets received for services — [IRS Form 8949 instructions](https://irs.gov/instructions/i8949)
- CoinLedger: separate types for Staking (income), Native Stake (outgoing) and Native Unstake (incoming). Self-transfers use Deposit/Withdrawal — [CoinLedger template guide](https://help.coinledger.io/en/articles/6028758-universal-manual-import-template-guide)
- 1099-DA: transfers in are noncovered; the outbound-transfer rule was not stated in the excerpt read — [IRS Form 1099-DA instructions](https://www.irs.gov/instructions/i1099da). Based on the listed "sale" definition, a transfer alone does not appear reportable, but this should be confirmed against the regulations or Pub. 1099.

### Common pitfalls (from sources and inference)
- Counting a staking reward twice: once as income when received, then again as a gain when sold with zero basis. The reward's fair market value on receipt must become basis.
- Double-counting a self-transfer: recording a withdrawal and a deposit as both a disposal and an acquisition. Needs matching by tx hash, amount, asset and timestamp (CoinLedger's matching approach).
- Network fees deducted in transit cause amount mismatches; the dashboard should allow a tolerance or a fee leg.
- Exchange-reported vs wallet-recorded transfers: the broker may report a transfer as a sale or as noncovered inflow; the dashboard should keep a reconciliation view.
- Wrapping, liquidity-pool and lending tokens may create disposals; these were not analysed in depth here.
- Unclaimed or auto-compounding staking rewards can make the reward timing differ from the on-chain event; timing should use the first date of control.

### Gaps
- The Rev. Rul. 2023-14 primary text was not fetched; statements are from secondary summaries (EY, Tax Adviser).
- Notice 2024-57 primary text was not fetched; the description is from the 1099-DA instructions.
- The treatment of staking reward income under UK rules (HMRC) was not researched.
- No primary source found on the rules for airdrops, hard forks or lending interest in this session.

## Source status summary
- Verified from primary text in this session: Form 8949 instructions (2025 edition page); Form 1099-DA instructions; HMRC CRYPTO22200; CoinLedger template guide.
- Secondary only: Rev. Proc. 2024-28 (Tax Adviser article); Rev. Rul. 2023-14 (EY, Tax Adviser); Koinly template (search summaries); OFX/QIF (search summaries and third-party specs).
- Not verified: CoinTracker template (403), Koinly full template, OFX 2.1.1 and 2.2 field list, complete QIF field table, Rev. Proc. 2024-28 section text, 2026 Form 1040 question wording, 2026 Form 8949 changes, non-US jurisdictions.
