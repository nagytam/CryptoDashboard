namespace CryptoDashboard.Domain.Tax;

/// <summary>
/// The crypto tax summaries of the tax page, for a private investor holding crypto as a private asset. Each entry is a short
/// first draft of the general rule, written from the rules the authorities describe. The summaries have not yet been checked
/// line by line against the official sources linked, so they must be checked before anyone relies on them. Thresholds,
/// rates and exemptions change; the official source is the reference.
/// </summary>
public static class CryptoTaxCatalog
{
    public static readonly IReadOnlyList<CryptoTaxRule> All =
    [
        new("USA", "United States", CryptoTaxTreatment.Taxed,
            "Crypto is property. Selling it, or swapping one coin for another, is a taxable event. Gains held one year or less are taxed as ordinary income; longer holdings get lower long-term rates.",
            "Holding for more than one year gives the long-term rate.",
            "Staking and mining rewards are income when received, at their value then.",
            "No federal wealth tax.",
            "IRS, digital assets", "https://www.irs.gov/filing/digital-assets"),

        new("CAN", "Canada", CryptoTaxTreatment.Taxed,
            "Half of a capital gain is taxable, and it is added to income. Frequent trading or a business can make the whole gain income.",
            "No holding period. The rate depends on total income.",
            "Staking and mining income is taxed as income or business income.",
            "No wealth tax.",
            "Canada Revenue Agency", "https://www.canada.ca/en/revenue-agency.html"),

        new("GBR", "United Kingdom", CryptoTaxTreatment.Taxed,
            "Capital Gains Tax applies to sales and swaps. Gains above the annual exempt amount are taxed at 18% or 24%, depending on income.",
            "Holdings are pooled at average cost, with same-day and 30-day matching rules.",
            "Staking and airdrop rewards are generally taxed as income.",
            "No wealth tax.",
            "HM Revenue & Customs, Cryptoassets Manual", "https://www.gov.uk/hmrc-internal-manuals/cryptoassets-manual"),

        new("DEU", "Germany", CryptoTaxTreatment.Conditional,
            "Gains from selling within one year of buying are taxable as income. Coins held for more than one year can be sold without tax.",
            "The one-year holding period decides the tax. Gains from short-term sales are tax-free up to a yearly allowance of €1,000.",
            "Staking rewards are generally income when they are received.",
            "No wealth tax.",
            "Federal Ministry of Finance", "https://www.bundesfinanzministerium.de"),

        new("FRA", "France", CryptoTaxTreatment.Conditional,
            "The net gain from selling crypto for money is taxed at a flat 30%, when the total sold in the year is above €305. Below that, the sales are exempt.",
            "No holding period.",
            "Staking and mining rewards may be taxed as income; check the rules for each reward.",
            "No wealth tax on crypto.",
            "Direction générale des Finances publiques", "https://www.impots.gouv.fr"),

        new("CHE", "Switzerland", CryptoTaxTreatment.Exempt,
            "Gains from selling crypto held as a private asset are tax-free. Professional trading is taxed as income.",
            "No holding period for private investors.",
            "Staking and mining income is taxed as income.",
            "Holdings count toward the cantonal wealth tax, valued at the end of the year.",
            "Federal Tax Administration", "https://www.estv.admin.ch"),

        new("NLD", "Netherlands", CryptoTaxTreatment.Exempt,
            "Private gains are not taxed separately. Crypto is part of savings and investments, which are taxed on a deemed return on the value held on 1 January (Box 3).",
            "No holding period.",
            "Income from a business, including trading as a business, is taxed as income.",
            "Box 3 taxes the deemed return on the holding.",
            "Belastingdienst", "https://www.belastingdienst.nl"),

        new("ESP", "Spain", CryptoTaxTreatment.Taxed,
            "Gains are savings income, taxed at progressive rates from about 19% to 30%.",
            "No holding period.",
            "Staking rewards are generally income.",
            "No wealth tax on crypto (the wealth tax depends on the region).",
            "Agencia Tributaria", "https://www.agenciatributaria.gob.es"),

        new("ITA", "Italy", CryptoTaxTreatment.Conditional,
            "Gains are taxed at a flat rate (33% from 2026, 26% before). Sales of crypto below €2,000 in the year are exempt.",
            "No holding period.",
            "Staking and mining income may be taxed as income.",
            "Crypto held abroad may fall under the tax on foreign financial assets (IVAFE).",
            "Agenzia delle Entrate", "https://www.agenziaentrate.gov.it"),

        new("PRT", "Portugal", CryptoTaxTreatment.Conditional,
            "Gains from crypto held for less than 365 days are taxed at 28%. Longer holdings are exempt.",
            "The 365-day holding period decides the tax.",
            "Rewards are taxed under the rules for income from capital, with some exceptions.",
            "No wealth tax.",
            "Autoridade Tributária", "https://www.portaldasfinancas.gov.pt"),

        new("AUT", "Austria", CryptoTaxTreatment.Conditional,
            "Gains from selling within one year of buying are taxed at 27.5%. Coins held for more than one year are exempt.",
            "The one-year holding period decides the tax.",
            "Staking rewards are taxed as capital income.",
            "No wealth tax.",
            "Federal Ministry of Finance", "https://www.bmf.gv.at"),

        new("JPN", "Japan", CryptoTaxTreatment.Taxed,
            "Gains are miscellaneous income, taxed at progressive income rates, up to about 55% with local tax. They are not taxed at a flat rate.",
            "No holding period.",
            "Staking and mining income is miscellaneous income.",
            "No wealth tax.",
            "National Tax Agency", "https://www.nta.go.jp"),

        new("AUS", "Australia", CryptoTaxTreatment.Taxed,
            "Crypto is a capital gains tax asset. A gain is taxed at the marginal rate, with a 50% discount for individuals who held it for more than 12 months.",
            "Holding for more than 12 months gives the 50% discount.",
            "Staking and mining rewards are income when received.",
            "No wealth tax.",
            "Australian Taxation Office", "https://www.ato.gov.au"),

        new("IND", "India", CryptoTaxTreatment.Taxed,
            "Gains from transferring virtual digital assets are taxed at a flat 30%, and losses cannot be set off against other income. A 1% tax is deducted at source on each transfer above a threshold.",
            "No holding period.",
            "Income from mining and staking is taxed at the flat 30%.",
            "No wealth tax.",
            "Income Tax Department", "https://www.incometax.gov.in"),

        new("BRA", "Brazil", CryptoTaxTreatment.Conditional,
            "Gains are taxed at 15%. A seller whose total crypto sales in a month are up to R$35,000 is exempt for that month.",
            "No holding period.",
            "Rewards may be taxed as income; check the rules for each reward.",
            "No wealth tax.",
            "Receita Federal", "https://www.gov.br/receitafederal"),

        new("SGP", "Singapore", CryptoTaxTreatment.Exempt,
            "There is no capital gains tax. Trading crypto as a business, or frequent trading, can be taxed as income.",
            "No holding period.",
            "Income from a business, mining or staking may be taxable.",
            "No wealth tax.",
            "Inland Revenue Authority of Singapore", "https://www.iras.gov.sg"),

        new("ARE", "United Arab Emirates", CryptoTaxTreatment.Exempt,
            "There is no personal income tax and no capital gains tax for individuals. Businesses are subject to corporate tax.",
            "No holding period.",
            "Income from a business is subject to corporate tax.",
            "No wealth tax.",
            "Federal Tax Authority", "https://tax.gov.ae"),

        new("CHN", "China", CryptoTaxTreatment.Unclear,
            "Crypto trading and exchanges are restricted for financial institutions, and the tax treatment of private gains is not clearly set out in a single rule.",
            "Not clearly set out.",
            "Not clearly set out.",
            "No wealth tax on crypto.",
            "State Taxation Administration", "https://www.chinatax.gov.cn"),
    ];
}
