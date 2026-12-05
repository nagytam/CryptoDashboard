using CryptoDashboard.Domain.Banks;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Holders;
using CryptoDashboard.Domain.Network;
using CryptoDashboard.Domain.Mortgages;
using CryptoDashboard.Domain.PensionFunds;
using CryptoDashboard.Domain.Pillar3a;
using CryptoDashboard.Domain.Regulation;
using CryptoDashboard.Domain.StockIndices;
using CryptoDashboard.Domain.Stocks;

namespace CryptoDashboard.Domain.Prices;

/// <summary>What a data source delivers: prices, or one of the economic series.</summary>
public enum DataSourceKind
{
    /// <summary>Daily candles. CryptoUpdater retrieves them and they are embedded in the web app.</summary>
    Daily,

    /// <summary>A live stream of ticks from an exchange.</summary>
    Realtime,

    /// <summary>The money supply series. CryptoUpdater retrieves it and it is embedded in the web app.</summary>
    MoneySupply,

    /// <summary>The national debt series. CryptoUpdater retrieves it and it is embedded in the web app.</summary>
    NationalDebt,

    /// <summary>The consumer price index series. CryptoUpdater retrieves it and it is embedded in the web app.</summary>
    Inflation,

    /// <summary>The US Treasury yields of the risk-free benchmark. CryptoUpdater retrieves them and they are embedded in the web app.</summary>
    RiskFreeRate,

    /// <summary>The crypto regulation survey of each country. It is compiled ahead of time and embedded in the web app.</summary>
    Regulation,

    /// <summary>The daily candles and the financial figures of the largest companies. CryptoUpdater retrieves them and they are embedded in the web app.</summary>
    StockMarket,

    /// <summary>The account with the largest balance of each coin. CryptoUpdater retrieves them and they are embedded in the web app.</summary>
    LargestHolders,

    /// <summary>The daily candles of the major stock market indices. CryptoUpdater retrieves them and they are embedded in the web app.</summary>
    StockIndices,

    /// <summary>The Säule 3a account rates of the Swiss providers. CryptoUpdater retrieves them and they are embedded in the web app.</summary>
    Pillar3a,

    /// <summary>The mortgage interest rates of the Swiss providers. CryptoUpdater retrieves them and they are embedded in the web app.</summary>
    MortgageOfferings,
    /// <summary>The largest banks and their crypto policy. It is compiled ahead of time and embedded in the web app.</summary>
    BankCryptoPolicy,

    /// <summary>The BVG minimum interest rates and the average rates of the pension funds. It is compiled ahead of time and embedded in the web app.</summary>
    PensionFundRates,

    /// <summary>A live stream of new Bitcoin blocks from a block explorer. The block explorer page streams it; it is not a price source.</summary>
    LiveBlocks,

    /// <summary>The network, supply, futures, sentiment, stablecoin and security figures. CryptoUpdater retrieves them and they are embedded in the web app.</summary>
    MarketData,
}

/// <summary>A named data source of one kind. The name is the key the settings store.</summary>
public sealed record DataSource(string Name, string Url, DataSourceKind Kind);

/// <summary>Every data source the application knows about, of every kind.</summary>
public static class DataSources
{
    public static readonly IReadOnlyList<DataSource> All =
    [
        .. PriceSources.All
            .Where(PriceSources.HasDailyHistory)
            .Select(source => new DataSource(source.Name, source.Url, DataSourceKind.Daily)),
        .. RealtimeSources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.Realtime)),
        .. MoneySupplySources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.MoneySupply)),
        .. NationalDebtSources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.NationalDebt)),
        .. InflationSources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.Inflation)),
        .. RiskFreeRateSources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.RiskFreeRate)),
        .. RegulationSources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.Regulation)),
        .. StockMarketSources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.StockMarket)),
        .. LargestHolderSources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.LargestHolders)),
        .. Pillar3aSources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.Pillar3a)),
        .. MortgageSources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.MortgageOfferings)),
        .. BankCryptoPolicySources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.BankCryptoPolicy)),
        .. StockIndexSources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.StockIndices)),
        .. PensionFundRateSources.All.Select(source => new DataSource(source.Name, source.Url, DataSourceKind.PensionFundRates)),
        .. MarketDataSources.All,
        .. BlockStreamSources.All,
    ];

    /// <summary>The sources of one kind, in declaration order.</summary>
    public static IReadOnlyList<DataSource> Of(DataSourceKind kind) =>
        All.Where(source => source.Kind == kind).ToList();
}
