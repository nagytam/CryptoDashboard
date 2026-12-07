using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Application.Banks;
using CryptoDashboard.Application.Economy;
using CryptoDashboard.Application.Forecasting;
using CryptoDashboard.Application.Holders;
using CryptoDashboard.Application.Pillar3a;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Regulation;
using CryptoDashboard.Application.Stocks;
using CryptoDashboard.Domain.Banks;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Forecasting;
using CryptoDashboard.Domain.Holders;
using CryptoDashboard.Domain.Pillar3a;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Regulation;
using CryptoDashboard.Domain.Stocks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class DataFeedToolsTests
{
    private static readonly string NL = Environment.NewLine;

    private static readonly DateOnly Day = new(2024, 6, 1);

    private static readonly FakePriceHistory Prices = new(
        new CoinHistory("BTCUSDT", "Bitcoin", Candles(60, 100m)),
        new CoinHistory("ETHUSDT", "Ethereum", []));

    private static IReadOnlyDictionary<string, System.Text.Json.JsonElement> Args(string json) => ToolArguments.Parse(json);

    private static IReadOnlyList<CoinPrice> Candles(int count, decimal close) =>
        Enumerable.Range(0, count)
            .Select(day => new CoinPrice(new DateOnly(2024, 1, 1).AddDays(day), close, close, close, close, 1m))
            .ToList();

    private static Stock Company(int rank, string symbol, string name, decimal marketCap, decimal close) =>
        new(
            new StockFundamentals(rank, symbol, name, "NASDAQ", "Technology", "Consumer Electronics", null, marketCap, null,
                "buy", new DateOnly(2024, 1, 2),
                new StockValuation(null, null, null, null, null, null, null, null, null, null),
                new StockFinancials(null, null, null, null, null, null, null, null, null)),
            [new CoinPrice(new DateOnly(2024, 1, 2), close, close, close, close, 1m)]);

    // ---- Live prices and forecasts ----

    [TestMethod]
    public async Task LivePrice_SaysSo_WhenNoTickHasArrived()
    {
        var live = new LivePriceService(Array.Empty<IRealtimePriceFeed>());

        var text = await new GetLivePriceTool(live, Prices).InvokeAsync(Args("{\"symbol\":\"BTC\"}"));

        StringAssert.StartsWith(text, "There is no live price for 'BTC'.");
    }

    [TestMethod]
    public async Task Forecast_RejectsAHorizonOutsideTheRange()
    {
        var text = await new GetPriceForecastTool(new FakeForecaster(null), Prices)
            .InvokeAsync(Args("{\"symbol\":\"BTC\",\"horizon_days\":365}"));

        Assert.AreEqual("The 'horizon_days' argument must be a whole number from 1 to 90.", text);
    }

    [TestMethod]
    public async Task Forecast_ReportsTheExpectedCloseOnTheHorizonDay()
    {
        var last = new DateOnly(2024, 2, 29);
        var forecast = new PriceForecast("BTCUSDT", "Bitcoin", last, 100m,
        [
            new ForecastPoint(last.AddDays(1), 101m, 95m, 107m),
            new ForecastPoint(last.AddDays(7), 110m, 100m, 120m),
        ]);

        var text = await new GetPriceForecastTool(new FakeForecaster(forecast), Prices)
            .InvokeAsync(Args("{\"symbol\":\"BTC\",\"horizon_days\":7}"));

        Assert.AreEqual(
            "Bitcoin (BTC), forecast from the daily closes up to 2024-02-29 (last close $100.00). " +
            "Expected close on 2024-03-07, 7 days ahead: $110.00, with the model's band from $100.00 to $120.00. " +
            "This is a statistical estimate, not financial advice.",
            text);
    }

    // ---- Economy ----

    [TestMethod]
    public async Task ConsumerPrices_ReportsTheLatestIndexAndTheYearlyInflation()
    {
        var cpi = new ConsumerPriceHistory("CPIAUCSL", "CPI for all urban consumers", "Index 1982-1984=100",
        [
            new ConsumerPricePoint(new DateOnly(2023, 1, 1), 300m),
            new ConsumerPricePoint(new DateOnly(2024, 1, 1), 309m),
        ]);

        var text = await new GetConsumerPricesTool(new FakeCpi(cpi)).InvokeAsync(Args("{}"));

        Assert.AreEqual(
            "CPI for all urban consumers (CPIAUCSL) on 2024-01-01: index 309.000 (Index 1982-1984=100). " +
            "Inflation over the year to 2024-01-01: +3.00%.",
            text);
    }

    [TestMethod]
    public async Task RateDecisions_ListsTheDecisionsOfOneBankFromTheDateOn()
    {
        var calendar = new FakeCalendar(
            new RateDecision(CentralBanks.FederalReserve, new DateOnly(2024, 3, 20)),
            new RateDecision(CentralBanks.EuropeanCentralBank, new DateOnly(2024, 6, 6)),
            new RateDecision(CentralBanks.FederalReserve, new DateOnly(2024, 6, 12)),
            new RateDecision(CentralBanks.FederalReserve, new DateOnly(2024, 7, 31)));

        var text = await new GetRateDecisionsTool(calendar, new FixedClock(new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero)))
            .InvokeAsync(Args("{\"bank\":\"federal\",\"from_date\":\"2024-06-01\"}"));

        Assert.AreEqual(string.Join(NL, "2024-06-12: US Federal Reserve", "2024-07-31: US Federal Reserve"), text);
    }

    [TestMethod]
    public async Task RateDecisions_DefaultToTodayWhenNoDateIsGiven()
    {
        var calendar = new FakeCalendar(
            new RateDecision(CentralBanks.FederalReserve, new DateOnly(2024, 6, 3)),
            new RateDecision(CentralBanks.EuropeanCentralBank, new DateOnly(2024, 6, 6)));

        var text = await new GetRateDecisionsTool(calendar, new FixedClock(new DateTimeOffset(2024, 6, 5, 12, 0, 0, TimeSpan.Zero)))
            .InvokeAsync(Args("{}"));

        Assert.AreEqual("2024-06-06: European Central Bank", text);
    }

    [TestMethod]
    public async Task ExchangeRate_ConvertsThroughUsDollars()
    {
        var fx = new FakeFx(
            new ExchangeRateHistory("EUR", "USD", "Euro", [new ExchangeRatePoint(new DateOnly(2024, 6, 3), 1.08m)]),
            new ExchangeRateHistory("USD", "JPY", "Yen", [new ExchangeRatePoint(new DateOnly(2024, 6, 3), 157m)]));

        var text = await new GetExchangeRateTool(fx).InvokeAsync(Args("{\"from\":\"eur\",\"to\":\"JPY\",\"amount\":100}"));

        Assert.AreEqual("100 EUR = 16,956.0000 JPY on 2024-06-03.", text);
    }

    [TestMethod]
    public async Task ExchangeRate_NamesTheCurrenciesItKnows_WhenOneIsUnknown()
    {
        var fx = new FakeFx(
            new ExchangeRateHistory("EUR", "USD", "Euro", [new ExchangeRatePoint(new DateOnly(2024, 6, 3), 1.08m)]),
            new ExchangeRateHistory("USD", "JPY", "Yen", [new ExchangeRatePoint(new DateOnly(2024, 6, 3), 157m)]));

        var text = await new GetExchangeRateTool(fx).InvokeAsync(Args("{\"from\":\"XYZ\",\"to\":\"USD\"}"));

        Assert.AreEqual("There is no rate for 'XYZ'. Currencies with rates: EUR, JPY, USD.", text);
    }

    // ---- Stocks ----

    [TestMethod]
    public async Task ListStocks_ShowsTheTotalAndTheLargestCompaniesFirst()
    {
        var market = new FakeStocks(
            Company(1, "AAPL", "Apple Inc.", 2_500_000_000_000m, 190m),
            Company(2, "MSFT", "Microsoft", 500_000_000_000m, 400m));

        var text = await new ListStocksTool(market).InvokeAsync(Args("{}"));

        Assert.AreEqual(
            "2 companies, total market capitalization $3.00T." + NL +
            "#1 AAPL Apple Inc.: market cap $2.50T, latest close $190.00 on 2024-01-02" + NL +
            "#2 MSFT Microsoft: market cap $500.00B, latest close $400.00 on 2024-01-02",
            text);
    }

    [TestMethod]
    public async Task GetStock_FindsACompanyByPartOfItsName_AndListsTheSymbolsWhenItIsUnknown()
    {
        var market = new FakeStocks(Company(1, "AAPL", "Apple Inc.", 2_500_000_000_000m, 190m));

        var found = await new GetStockTool(market).InvokeAsync(Args("{\"symbol\":\"apple\"}"));
        var unknown = await new GetStockTool(market).InvokeAsync(Args("{\"symbol\":\"XYZ\"}"));

        StringAssert.StartsWith(found, "Apple Inc. (AAPL), rank 1 by market cap, Technology, Consumer Electronics, listed on NASDAQ.");
        Assert.AreEqual("There is no stock data for 'XYZ'. Companies: AAPL.", unknown);
    }

    // ---- Holders ----

    [TestMethod]
    public async Task LargestHolders_NarrowsToOneCoin()
    {
        var holders = new FakeLargestHolders(
            new LargestHolder("ETH", "Blockscout", "0xabc", 1000m, "Binance 14", false, Day),
            new LargestHolder("XRP", "XRPScan", "rExample", 2_500_000m, null, false, Day));

        var eth = await new GetLargestHoldersTool(holders).InvokeAsync(Args("{\"symbol\":\"ETH\"}"));
        var btc = await new GetLargestHoldersTool(holders).InvokeAsync(Args("{\"symbol\":\"BTC\"}"));

        Assert.AreEqual("ETH: 1,000 coins at 0xabc, label Binance 14, from Blockscout on 2024-06-01.", eth);
        Assert.AreEqual("There is no largest holder data for 'BTC'. Coins with data: ETH, XRP.", btc);
    }

    // ---- Crypto policy ----

    [TestMethod]
    public async Task CryptoRegulation_CountsTheStatusesAndFiltersByStatus()
    {
        var survey = new RegulationSurvey(RegulationSources.Survey.Name, Day,
        [
            new CountryRegulation("JPN", "Japan", RegulationStatus.Regulated, "Licensed exchanges"),
            new CountryRegulation("USA", "United States", RegulationStatus.Unregulated, "No federal framework"),
            new CountryRegulation("CHN", "China", RegulationStatus.Prohibited, "Trading banned."),
        ]);
        var tool = new GetCryptoRegulationTool(new FakeRegulation(survey));
        var header = "Crypto regulation survey as of 2024-06-01: 3 countries. By status: Regulated 1, Unregulated 1, Prohibited 1.";

        var limited = await tool.InvokeAsync(Args("{\"limit\":1}"));
        var prohibited = await tool.InvokeAsync(Args("{\"status\":\"prohibited\"}"));
        var invalid = await tool.InvokeAsync(Args("{\"status\":\"Banned\"}"));

        Assert.AreEqual(
            header + NL + "Japan (JPN): Regulated. Licensed exchanges" + NL +
            "Showing 1 of 3 countries. Ask with a filter to see the others.",
            limited);
        Assert.AreEqual(header + NL + "China (CHN): Prohibited. Trading banned.", prohibited);
        Assert.AreEqual("'status' must be one of: Regulated, Unregulated, Restricted, Prohibited.", invalid);
    }

    [TestMethod]
    public async Task BankCryptoPolicies_FiltersByStance()
    {
        var list = new BankCryptoPolicyList("Top 100 banks crypto policy", Day,
        [
            new BankCryptoPolicy(1, "Alpha Bank", "USA", "United States", 2500m, BankCryptoStance.Active, "Offers custody."),
            new BankCryptoPolicy(2, "Beta Bank", "JPN", "Japan", 1800m, BankCryptoStance.Exploring, "Pilot only."),
        ]);

        var text = await new GetBankCryptoPoliciesTool(new FakeBanks(list)).InvokeAsync(Args("{\"stance\":\"Active\"}"));

        Assert.AreEqual(
            "Top 100 banks crypto policy as of 2024-06-01: 2 banks. By stance: Active 1, Exploring 1." + NL +
            "#1 Alpha Bank (United States), assets $2,500 billion, Active: Offers custody.",
            text);
    }

    // ---- Säule 3a ----

    [TestMethod]
    public async Task Pillar3aRates_ListsTheHighestRateFirst()
    {
        var rates = new Pillar3aAccountRates(Pillar3aSources.VermogensZentrum.Name, Day,
        [
            new Pillar3aAccountOffer("Bank X", 1.0m),
            new Pillar3aAccountOffer("Bank Y", 1.5m),
        ]);

        var text = await new GetPillar3aRatesTool(new FakePillar3a(rates)).InvokeAsync(Args("{}"));

        Assert.AreEqual(
            "Säule 3a account rates from VermögensZentrum as of 2024-06-01: 2 offers, highest rate first." + NL +
            "Bank Y: 1.50%" + NL + "Bank X: 1.00%",
            text);
    }

    // ---- Fakes for the ports ----

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeForecaster(PriceForecast? forecast) : IPriceForecaster
    {
        public PriceForecast? Forecast(CoinHistory coin, int horizonDays) => forecast;

        public ForecastBacktest? Backtest(CoinHistory coin, int horizonDays) => null;
    }

    private sealed class FakeCpi(ConsumerPriceHistory? history) : IConsumerPriceHistory
    {
        public ConsumerPriceHistory? UsCpi => history;
    }

    private sealed class FakeCalendar(params RateDecision[] decisions) : IRateDecisionCalendar
    {
        public IReadOnlyList<RateDecision> Decisions => decisions;
    }

    private sealed class FakeFx(params ExchangeRateHistory[] series) : IExchangeRateHistory
    {
        public IReadOnlyList<ExchangeRateHistory> Series => series;
    }

    private sealed class FakeStocks(params Stock[] stocks) : IStockMarket
    {
        public IReadOnlyList<Stock> Stocks => stocks;
    }

    private sealed class FakeLargestHolders(params LargestHolder[] holders) : ILargestHolders
    {
        public IReadOnlyList<LargestHolder> Holders => holders;
    }

    private sealed class FakeRegulation(RegulationSurvey survey) : ICryptoRegulationSurvey
    {
        public RegulationSurvey? For(string sourceName) => sourceName == survey.SourceName ? survey : null;
    }

    private sealed class FakeBanks(BankCryptoPolicyList list) : IBankCryptoPolicies
    {
        public BankCryptoPolicyList? For(string sourceName) => sourceName == list.SourceName ? list : null;
    }

    private sealed class FakePillar3a(Pillar3aAccountRates rates) : IPillar3aAccounts
    {
        public Pillar3aAccountRates? For(string sourceName) => sourceName == rates.Source ? rates : null;
    }
}
