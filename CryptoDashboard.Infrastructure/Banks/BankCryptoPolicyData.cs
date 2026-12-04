using CryptoDashboard.Domain.Banks;
using static CryptoDashboard.Domain.Banks.BankCryptoStance;

namespace CryptoDashboard.Infrastructure.Banks;

/// <summary>
/// The top 50 banks by total assets and their crypto policy, compiled into the assembly. The ranking and the total
/// assets (US$ billion, April 2026) are S&amp;P Global Market Intelligence's ranking as reported, from Wikipedia's
/// "List of largest banks". The policies come from public reporting and the banks' own announcements, found
/// in December 2026. Where no reliable source was found, the entry says so as <see cref="NotVerified"/>. The
/// policies change quickly: each entry is a snapshot and is not financial or legal advice.
/// </summary>
internal static class BankCryptoPolicyData
{
    /// <summary>The date this snapshot was compiled into the application. Update it whenever the entries change.</summary>
    public static readonly DateOnly AsOf = new(2026, 12, 4);

    private const string ChinaRule =
        "Mainland rules bar banks from crypto trading, clearing and settlement, and the 2026 notice keeps that ban. Stablecoin issuance is banned too.";

    public static readonly IReadOnlyList<BankCryptoPolicy> Banks =
    [
        new(1, "Industrial and Commercial Bank of China", "CHN", "China", 7645.80m, Restricted, ChinaRule),
        new(2, "Agricultural Bank of China", "CHN", "China", 6974.82m, Restricted, ChinaRule),
        new(3, "China Construction Bank", "CHN", "China", 6524.05m, Restricted, ChinaRule),
        new(4, "Bank of China", "CHN", "China", 5484.11m, Restricted, ChinaRule),
        new(5, "JPMorgan Chase", "USA", "United States", 4424.90m, Limited,
            "Runs the JPMD deposit token for institutional clients. Institutional crypto trading is still under review, and its CEO has been critical of bitcoin."),
        new(6, "HSBC", "GBR", "United Kingdom", 3444.82m, NotVerified,
            "No reliable source was found for HSBC's crypto services. The UK allows retail access to crypto ETNs listed on UK exchanges from October 2025."),
        new(7, "Bank of America", "USA", "United States", 3411.74m, Limited,
            "Financial advisers may recommend spot bitcoin ETFs to clients, per 2026 reporting. No direct crypto trading or custody was found."),
        new(8, "BNP Paribas", "FRA", "France", 3279.30m, Exploring,
            "Joins the 12-bank euro stablecoin venture Qivalis, targeting a 2026 launch under MiCA. Client crypto services were not confirmed."),
        new(9, "Crédit Agricole", "FRA", "France", 3148.91m, NotVerified,
            "No reliable source was found for the bank's crypto policy when the list was compiled."),
        new(10, "Postal Savings Bank of China", "CHN", "China", 2671.00m, Restricted, ChinaRule),
        new(11, "Mitsubishi UFJ Financial Group", "JPN", "Japan", 2666.71m, Exploring,
            "Co-issues a joint yen stablecoin with Mizuho and SMBC, aiming for live commercial transactions by March 2027. No crypto trading for clients was found."),
        new(12, "Citigroup", "USA", "United States", 2622.20m, Limited,
            "Plans to launch institutional bitcoin custody in 2026, so clients can hold bitcoin in the accounts they use for other assets. No retail crypto trading was found."),
        new(13, "Banco Santander", "ESP", "Spain", 2251.97m, Active,
            "Offers crypto trading and custody to retail and institutional clients in Spain under MiCA, and through Openbank in Germany."),
        new(14, "Bank of Communications", "CHN", "China", 2222.98m, Restricted, ChinaRule),
        new(15, "Wells Fargo", "USA", "United States", 2148.63m, Limited,
            "Offers bitcoin-backed loans to institutional clients. Crypto trading or custody for clients was not found."),
        new(16, "Barclays", "GBR", "United Kingdom", 2078.28m, NotVerified,
            "No reliable source was found for Barclays' crypto policy. Retail access to crypto ETNs is allowed in the UK from October 2025."),
        new(17, "SMBC Group", "JPN", "Japan", 2020.13m, Exploring,
            "Co-issues the joint yen stablecoin with MUFG and Mizuho, aiming for live transactions by March 2027."),
        new(18, "Société Générale", "FRA", "France", 1986.83m, Limited,
            "Issues stablecoins and tokenised assets for institutional clients through SG-FORGE. No retail crypto trading was found."),
        new(19, "Mizuho Financial Group", "JPN", "Japan", 1897.91m, Exploring,
            "Co-issues the joint yen stablecoin with MUFG and SMBC, aiming for live transactions by March 2027."),
        new(20, "China Merchants Bank", "CHN", "China", 1868.71m, Restricted, ChinaRule),
        new(21, "BPCE Group", "FRA", "France", 1813.02m, Active,
            "Offers crypto services to retail and institutional clients, per 2026 reporting on European banks."),
        new(22, "Goldman Sachs", "USA", "United States", 1809.32m, NotVerified,
            "No 2026 source was found for Goldman Sachs' crypto services when the list was compiled."),
        new(23, "Royal Bank of Canada", "CAN", "Canada", 1726.91m, Limited,
            "Clients can buy crypto indirectly through a CIRO-registered platform, using debit cards and Interac e-Transfer. RBC is reported to have tightened crypto payment rules in late 2025."),
        new(24, "Deutsche Bank", "DEU", "Germany", 1684.94m, Limited,
            "Has applied for a MiCA licence for institutional bitcoin and ether custody. Reports disagree on whether the service is live."),
        new(25, "UBS", "CHE", "Switzerland", 1617.43m, Limited,
            "Reported to offer direct bitcoin and ether trading to select Swiss private banking clients from January 2026, using outside partners."),
        new(26, "Industrial Bank", "CHN", "China", 1586.16m, Restricted, ChinaRule),
        new(27, "Toronto-Dominion Bank", "CAN", "Canada", 1547.69m, Limited,
            "Clients can buy crypto indirectly through a CIRO-registered platform, using Interac e-Transfer. TD is reported to be among the more accommodating Canadian banks."),
        new(28, "Japan Post Bank", "JPN", "Japan", 1451.31m, NotVerified,
            "No reliable source was found for Japan Post Bank's crypto policy when the list was compiled."),
        new(29, "China CITIC Bank", "CHN", "China", 1448.45m, Restricted, ChinaRule),
        new(30, "Crédit Mutuel", "FRA", "France", 1441.94m, NotVerified,
            "No reliable source was found for the bank's crypto policy when the list was compiled."),
        new(31, "Shanghai Pudong Development Bank", "CHN", "China", 1441.40m, Restricted, ChinaRule),
        new(32, "Morgan Stanley", "USA", "United States", 1420.27m, Limited,
            "Gives wealth clients access to spot bitcoin ETFs. Direct trading of bitcoin, ether and Solana on E*Trade is being prepared, and a national trust bank charter was applied for in February 2026."),
        new(33, "Lloyds Banking Group", "GBR", "United Kingdom", 1270.62m, NotVerified,
            "No reliable source was found for Lloyds' crypto policy when the list was compiled."),
        new(34, "ING Group", "NLD", "Netherlands", 1238.00m, Limited,
            "Reported to have launched a crypto offer at ING Deutschland in February 2026, and joins the Qivalis euro stablecoin venture."),
        new(35, "Intesa Sanpaolo", "ITA", "Italy", 1127.02m, NotVerified,
            "No reliable source was found for Intesa Sanpaolo's crypto policy when the list was compiled."),
        new(36, "China Minsheng Bank", "CHN", "China", 1119.83m, Restricted, ChinaRule),
        new(37, "Scotiabank", "CAN", "Canada", 1088.15m, Limited,
            "Its asset manager launched a multi-crypto ETF with 3iQ in March 2026, covering bitcoin, ether, solana and XRP. Direct crypto trading was not found."),
        new(38, "Bank of Montreal", "CAN", "Canada", 1069.57m, NotVerified,
            "Held US bitcoin ETFs according to 2024 filings. No 2026 client offer was confirmed."),
        new(39, "China Everbright Bank", "CHN", "China", 1024.44m, Restricted, ChinaRule),
        new(40, "UniCredit", "ITA", "Italy", 1021.77m, NotVerified,
            "No reliable source was found for UniCredit's crypto policy when the list was compiled."),
        new(41, "Banco Bilbao Vizcaya Argentaria", "ESP", "Spain", 1005.77m, Active,
            "Offers crypto trading and custody to retail and institutional clients in Spain under MiCA, per 2026 reporting on European banks."),
        new(42, "NatWest Group", "GBR", "United Kingdom", 961.71m, NotVerified,
            "No reliable source was found for NatWest's crypto policy when the list was compiled."),
        new(43, "Commonwealth Bank", "AUS", "Australia", 955.00m, Restricted,
            "Sets a monthly limit of A$10,000 on customer payments to buy crypto from exchanges, and applies a risk-based framework to crypto customers. It offers no crypto service of its own."),
        new(44, "Standard Chartered", "GBR", "United Kingdom", 919.96m, Exploring,
            "Has tested or launched stablecoin projects. Crypto custody or trading for clients was not confirmed."),
        new(45, "State Bank of India", "IND", "India", 877.07m, NotVerified,
            "No public crypto service was found. The Supreme Court set aside the RBI's 2018 ban on banks dealing in virtual currencies in 2020."),
        new(46, "Sberbank", "RUS", "Russia", 870.03m, Restricted,
            "Russian rules limit crypto purchases to qualified investors and licensed platforms. No public retail crypto service was found."),
        new(47, "ANZ Group", "AUS", "Australia", 857.93m, Exploring,
            "Has tested or launched stablecoin services in Australia. No crypto trading for clients was found."),
        new(48, "La Banque postale", "FRA", "France", 851.81m, NotVerified,
            "No reliable source was found for La Banque postale's crypto policy when the list was compiled."),
        new(49, "Ping An Bank", "CHN", "China", 847.22m, Restricted, ChinaRule),
        new(50, "CIBC", "CAN", "Canada", 834.98m, Limited,
            "CIBC Mellon is reported to have launched institutional digital asset custody in November 2026, with BNY as subcustodian. Retail crypto trading was not found."),
    ];
}
