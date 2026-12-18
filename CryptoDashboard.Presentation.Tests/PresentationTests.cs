using CryptoDashboard.Charts;
using CryptoDashboard.Configuration;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Simulation;
using CryptoDashboard.Infrastructure.Assistant;
using CryptoDashboard.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class ChartMappingTests
{
    [TestMethod]
    public void ChartCandle_ConvertsTheDateAndPricesForTheChart()
    {
        var candle = new CoinPrice(new DateOnly(2024, 1, 5), 100.5m, 110m, 99m, 105m, 1234m);

        var chart = ChartCandle.From(candle);

        Assert.AreEqual(new DateTime(2024, 1, 5), chart.Date);
        Assert.AreEqual(100.5, chart.Open);
        Assert.AreEqual(110, chart.High);
        Assert.AreEqual(99, chart.Low);
        Assert.AreEqual(105, chart.Close);
        Assert.AreEqual(1234, chart.Volume);
    }

    [TestMethod]
    public void ChartPoint_ConvertsTheEquityValueForTheLineSeries()
    {
        var point = ChartPoint.From(new EquityPoint(new DateOnly(2024, 2, 1), 1250.75m));

        Assert.AreEqual(new DateTime(2024, 2, 1), point.Date);
        Assert.AreEqual(1250.75, point.Value);
    }
}

[TestClass]
public class PriceStyleTests
{
    [TestMethod]
    public void ChangeClass_IsMutedWithoutAValue()
    {
        Assert.AreEqual("text-muted", PriceStyle.ChangeClass(null));
    }

    [TestMethod]
    [DataRow(0d, "text-success")]
    [DataRow(2.5, "text-success")]
    [DataRow(-0.1, "text-danger")]
    public void ChangeClass_IsGreenForGainsAndRedForLosses(double percent, string expected)
    {
        Assert.AreEqual(expected, PriceStyle.ChangeClass((decimal)percent));
    }
}

[TestClass]
public class GeminiNanoConfigurationTests
{
    private static IConfiguration Config(params (string Key, string Value)[] settings) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(settings.ToDictionary(setting => setting.Key, setting => (string?)setting.Value))
            .Build();

    [TestMethod]
    public void Read_WithoutSettings_UsesTheBrowserDefaults()
    {
        var settings = GeminiNanoConfiguration.Read(Config());

        Assert.AreEqual(GeminiNanoTransport.Browser, settings.Transport);
        Assert.AreEqual("http://localhost:8080/v1", settings.Endpoint);
        Assert.AreEqual("gemini-nano", settings.Model);
        Assert.AreEqual(0.2, settings.Temperature);
        Assert.AreEqual(5, settings.MaxToolRounds);
    }

    [TestMethod]
    public void Read_TakesEverySetting()
    {
        var settings = GeminiNanoConfiguration.Read(Config(
            ("GeminiNano:Transport", "Http"),
            ("GeminiNano:Endpoint", "http://example.test/v1"),
            ("GeminiNano:ApiKey", "key"),
            ("GeminiNano:Model", "other"),
            ("GeminiNano:Temperature", "0.7"),
            ("GeminiNano:MaxToolRounds", "3")));

        Assert.AreEqual(GeminiNanoTransport.Http, settings.Transport);
        Assert.AreEqual("http://example.test/v1", settings.Endpoint);
        Assert.AreEqual("key", settings.ApiKey);
        Assert.AreEqual("other", settings.Model);
        Assert.AreEqual(0.7, settings.Temperature);
        Assert.AreEqual(3, settings.MaxToolRounds);
    }

    [TestMethod]
    public void Read_IgnoresValuesThatAreNotValid()
    {
        var settings = GeminiNanoConfiguration.Read(Config(
            ("GeminiNano:Transport", "carrier pigeon"),
            ("GeminiNano:Temperature", "hot"),
            ("GeminiNano:MaxToolRounds", "0")));

        Assert.AreEqual(GeminiNanoTransport.Browser, settings.Transport);
        Assert.AreEqual(0.2, settings.Temperature);
        Assert.AreEqual(5, settings.MaxToolRounds);
    }

    [TestMethod]
    public void Read_BrowserModel_DefaultsToGeminiNanoAndIgnoresUnknownIds()
    {
        Assert.AreEqual("gemini-nano", GeminiNanoConfiguration.Read(Config()).BrowserModel);
        Assert.AreEqual("gemini-nano", GeminiNanoConfiguration.Read(Config(("GeminiNano:BrowserModel", "no-such-model"))).BrowserModel);
        Assert.AreEqual(
            "Qwen2.5-0.5B-Instruct-q4f16_1-MLC",
            GeminiNanoConfiguration.Read(Config(("GeminiNano:BrowserModel", "Qwen2.5-0.5B-Instruct-q4f16_1-MLC"))).BrowserModel);
    }
}
