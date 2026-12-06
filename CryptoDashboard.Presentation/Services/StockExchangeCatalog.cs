namespace CryptoDashboard.Services;

/// <summary>The region a stock exchange is counted in, as the World Federation of Exchanges groups them.</summary>
public enum StockExchangeRegion
{
    Americas,
    AsiaPacific,
    Emea,
}

/// <summary>
/// A stock exchange and the market value of its domestic listed companies, in US dollar millions.
/// <see cref="Country"/> is the ISO 3166 code of the country whose flag is shown; EU for the euro area.
/// Names and cities are proper nouns and are not translated.
/// </summary>
public sealed record StockExchange(string Name, string City, string Country, StockExchangeRegion Region, decimal MarketCapMillions)
{
    /// <summary>The flag as a pair of regional-indicator symbols.</summary>
    public string Flag => string.Concat(Country.Select(letter => char.ConvertFromUtf32(0x1F1E6 + (letter - 'A'))));
}

/// <summary>
/// The stock exchanges of the world that the World Federation of Exchanges reports, with the domestic market
/// capitalization of each at the end of May 2026. The figures are a snapshot: update them when the federation
/// publishes a new month, and keep <see cref="AsOf"/> in step.
/// </summary>
public static class StockExchangeCatalog
{
    /// <summary>The month of the market capitalization figures, as published by the World Federation of Exchanges.</summary>
    public static readonly DateOnly AsOf = new(2026, 5, 31);

    public static readonly StockExchange[] Exchanges =
    [
        // Americas
        new("Nasdaq US", "New York", "US", StockExchangeRegion.Americas, 43_737_640.78m),
        new("NYSE", "New York", "US", StockExchangeRegion.Americas, 32_409_170.05m),
        new("TMX Group", "Toronto", "CA", StockExchangeRegion.Americas, 5_003_353.38m),
        new("B3 - Brasil Bolsa Balcão", "São Paulo", "BR", StockExchangeRegion.Americas, 957_633.15m),
        new("Bolsa Mexicana de Valores", "Mexico City", "MX", StockExchangeRegion.Americas, 592_284.80m),
        new("Bolsa de Comercio de Santiago", "Santiago", "CL", StockExchangeRegion.Americas, 292_694.58m),
        new("Bolsa Electronica de Chile", "Santiago", "CL", StockExchangeRegion.Americas, 156_941.69m),
        new("Bolsa de Valores de Colombia", "Bogotá", "CO", StockExchangeRegion.Americas, 145_514.61m),
        new("Bolsa de Valores de Lima", "Lima", "PE", StockExchangeRegion.Americas, 116_742.96m),
        new("Bolsa Latinoamericana de Valores (Latinex)", "Panama City", "PA", StockExchangeRegion.Americas, 35_010.00m),
        new("Canadian Securities Exchange", "Toronto", "CA", StockExchangeRegion.Americas, 16_985.61m),
        new("Jamaica Stock Exchange", "Kingston", "JM", StockExchangeRegion.Americas, 12_446.05m),
        new("Bolsa Nacional de Valores de Costa Rica", "San José", "CR", StockExchangeRegion.Americas, 3_976.66m),
        new("Bermuda Stock Exchange", "Hamilton", "BM", StockExchangeRegion.Americas, 2_428.81m),

        // Asia-Pacific
        new("Shanghai Stock Exchange", "Shanghai", "CN", StockExchangeRegion.AsiaPacific, 9_844_431.05m),
        new("Japan Exchange Group", "Tokyo", "JP", StockExchangeRegion.AsiaPacific, 8_673_505.53m),
        new("Shenzhen Stock Exchange", "Shenzhen", "CN", StockExchangeRegion.AsiaPacific, 7_066_563.87m),
        new("Hong Kong Exchanges and Clearing", "Hong Kong", "HK", StockExchangeRegion.AsiaPacific, 6_004_919.77m),
        new("Korea Exchange", "Seoul", "KR", StockExchangeRegion.AsiaPacific, 4_949_484.70m),
        new("National Stock Exchange of India", "Mumbai", "IN", StockExchangeRegion.AsiaPacific, 4_907_077.18m),
        new("BSE India Limited", "Mumbai", "IN", StockExchangeRegion.AsiaPacific, 4_903_177.70m),
        new("Taiwan Stock Exchange", "Taipei", "TW", StockExchangeRegion.AsiaPacific, 4_559_067.10m),
        new("ASX Australian Securities Exchange", "Sydney", "AU", StockExchangeRegion.AsiaPacific, 2_194_753.80m),
        new("Astana International Exchange", "Astana", "KZ", StockExchangeRegion.AsiaPacific, 110_876.72m),
        new("NZX Limited", "Wellington", "NZ", StockExchangeRegion.AsiaPacific, 99_898.60m),
        new("Kazakhstan Stock Exchange", "Almaty", "KZ", StockExchangeRegion.AsiaPacific, 99_488.59m),
        new("National Equities Exchange and Quotations", "Beijing", "CN", StockExchangeRegion.AsiaPacific, 60_441.49m),
        new("Singapore Exchange", "Singapore", "SG", StockExchangeRegion.AsiaPacific, 872_929.51m),
        new("Indonesia Stock Exchange", "Jakarta", "ID", StockExchangeRegion.AsiaPacific, 631_300.79m),
        new("The Stock Exchange of Thailand", "Bangkok", "TH", StockExchangeRegion.AsiaPacific, 607_412.42m),
        new("Bursa Malaysia", "Kuala Lumpur", "MY", StockExchangeRegion.AsiaPacific, 509_819.73m),
        new("Hochiminh Stock Exchange", "Ho Chi Minh City", "VN", StockExchangeRegion.AsiaPacific, 333_417.06m),
        new("Taipei Exchange", "Taipei", "TW", StockExchangeRegion.AsiaPacific, 370_019.47m),
        new("Philippine Stock Exchange", "Manila", "PH", StockExchangeRegion.AsiaPacific, 211_957.55m),
        new("Pakistan Stock Exchange", "Karachi", "PK", StockExchangeRegion.AsiaPacific, 68_619.59m),
        new("Tashkent Stock Exchange", "Tashkent", "UZ", StockExchangeRegion.AsiaPacific, 33_472.12m),
        new("Dhaka Stock Exchange", "Dhaka", "BD", StockExchangeRegion.AsiaPacific, 27_904.91m),
        new("Colombo Stock Exchange", "Colombo", "LK", StockExchangeRegion.AsiaPacific, 25_748.79m),
        new("Baku Stock Exchange", "Baku", "AZ", StockExchangeRegion.AsiaPacific, 1_517.35m),
        new("Royal Securities Exchange of Bhutan", "Thimphu", "BT", StockExchangeRegion.AsiaPacific, 576.43m),

        // Europe, the Middle East and Africa
        new("Euronext", "Paris", "EU", StockExchangeRegion.Emea, 8_136_291.91m),
        new("Saudi Exchange (Tadawul)", "Riyadh", "SA", StockExchangeRegion.Emea, 2_633_519.68m),
        new("SIX Swiss Exchange", "Zurich", "CH", StockExchangeRegion.Emea, 2_607_709.40m),
        new("Deutsche Boerse AG", "Frankfurt", "DE", StockExchangeRegion.Emea, 2_877_509.56m),
        new("Nasdaq Nordic and Baltics", "Stockholm", "SE", StockExchangeRegion.Emea, 2_421_603.44m),
        new("Johannesburg Stock Exchange", "Johannesburg", "ZA", StockExchangeRegion.Emea, 1_443_222.79m),
        new("BME Spanish Exchanges", "Madrid", "ES", StockExchangeRegion.Emea, 1_334_083.38m),
        new("Abu Dhabi Securities Exchange", "Abu Dhabi", "AE", StockExchangeRegion.Emea, 802_178.85m),
        new("Tel-Aviv Stock Exchange", "Tel Aviv", "IL", StockExchangeRegion.Emea, 796_981.01m),
        new("Borsa Istanbul", "Istanbul", "TR", StockExchangeRegion.Emea, 489_795.11m),
        new("Dubai Financial Market", "Dubai", "AE", StockExchangeRegion.Emea, 243_788.96m),
        new("Vienna Stock Exchange", "Vienna", "AT", StockExchangeRegion.Emea, 232_680.95m),
        new("Warsaw Stock Exchange", "Warsaw", "PL", StockExchangeRegion.Emea, 353_700.60m),
        new("Qatar Stock Exchange", "Doha", "QA", StockExchangeRegion.Emea, 174_903.18m),
        new("Boursa Kuwait", "Kuwait City", "KW", StockExchangeRegion.Emea, 170_853.72m),
        new("Athens Stock Exchange", "Athens", "GR", StockExchangeRegion.Emea, 152_128.97m),
        new("Nigerian Exchange", "Lagos", "NG", StockExchangeRegion.Emea, 139_694.97m),
        new("Bourse de Casablanca", "Casablanca", "MA", StockExchangeRegion.Emea, 117_688.91m),
        new("Luxembourg Stock Exchange", "Luxembourg", "LU", StockExchangeRegion.Emea, 91_693.00m),
        new("Bucharest Stock Exchange", "Bucharest", "RO", StockExchangeRegion.Emea, 85_759.40m),
        new("Budapest Stock Exchange", "Budapest", "HU", StockExchangeRegion.Emea, 70_030.87m),
        new("The Egyptian Exchange", "Cairo", "EG", StockExchangeRegion.Emea, 68_876.22m),
        new("Prague Stock Exchange", "Prague", "CZ", StockExchangeRegion.Emea, 52_091.41m),
        new("Amman Stock Exchange", "Amman", "JO", StockExchangeRegion.Emea, 42_982.74m),
        new("Zagreb Stock Exchange", "Zagreb", "HR", StockExchangeRegion.Emea, 38_893.31m),
        new("Cyprus Stock Exchange", "Nicosia", "CY", StockExchangeRegion.Emea, 30_237.58m),
        new("BRVM", "Abidjan", "CI", StockExchangeRegion.Emea, 29_096.03m),
        new("Ghana Stock Exchange", "Accra", "GH", StockExchangeRegion.Emea, 23_947.75m),
        new("Ljubljana Stock Exchange", "Ljubljana", "SI", StockExchangeRegion.Emea, 24_983.96m),
        new("Dar Es Salaam Stock Exchange", "Dar es Salaam", "TZ", StockExchangeRegion.Emea, 12_902.83m),
        new("Bulgarian Stock Exchange", "Sofia", "BG", StockExchangeRegion.Emea, 11_620.02m),
        new("Tunis Stock Exchange", "Tunis", "TN", StockExchangeRegion.Emea, 15_397.27m),
        new("Lusaka Securities Exchange", "Lusaka", "ZM", StockExchangeRegion.Emea, 17_322.78m),
        new("Bahrain Bourse", "Manama", "BH", StockExchangeRegion.Emea, 20_323.92m),
        new("Stock Exchange of Mauritius", "Port Louis", "MU", StockExchangeRegion.Emea, 8_327.83m),
        new("Malta Stock Exchange", "Valletta", "MT", StockExchangeRegion.Emea, 5_453.63m),
        new("Belarusian Currency and Stock Exchange", "Minsk", "BY", StockExchangeRegion.Emea, 5_257.49m),
        new("Palestine Exchange", "Ramallah", "PS", StockExchangeRegion.Emea, 5_037.81m),
        new("Rwanda Stock Exchange", "Kigali", "RW", StockExchangeRegion.Emea, 4_461.58m),
        new("Namibia Securities Exchange", "Windhoek", "NA", StockExchangeRegion.Emea, 3_583.73m),
        new("Bratislava Stock Exchange", "Bratislava", "SK", StockExchangeRegion.Emea, 3_071.29m),
    ];
}
