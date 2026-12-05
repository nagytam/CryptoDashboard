namespace CryptoDashboard.Domain.Prices;

/// <summary>
/// The sources of the network, supply, futures, sentiment, stablecoin and security figures. CryptoUpdater retrieves them
/// and they are embedded in the web app. Each source is listed on the Settings page with the pages it feeds.
/// </summary>
public static class MarketDataSources
{
    public static readonly IReadOnlyList<DataSource> All =
    [
        new("mempool.space", "https://mempool.space", DataSourceKind.MarketData),
        new("Blockscout", "https://eth.blockscout.com", DataSourceKind.MarketData),
        new("CoinGecko", "https://www.coingecko.com", DataSourceKind.MarketData),
        new("Binance futures", "https://www.binance.com/en/futures", DataSourceKind.MarketData),
        new("alternative.me", "https://alternative.me/crypto/fear-and-greed-index/", DataSourceKind.MarketData),
        new("DefiLlama", "https://defillama.com", DataSourceKind.MarketData),
    ];
}
