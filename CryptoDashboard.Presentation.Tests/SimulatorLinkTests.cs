using CryptoDashboard.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class SimulatorLinkTests
{
    [TestMethod]
    public void ParseQuery_DecodesKeysAndValues()
    {
        var query = SimulatorLink.ParseQuery("?coin=BTCUSDT&range=1%20Y&note=a+b");

        Assert.AreEqual("BTCUSDT", query["coin"]);
        Assert.AreEqual("1 Y", query["range"]);
        Assert.AreEqual("a b", query["note"]);
    }

    [TestMethod]
    public void ParseQuery_AcceptsAnEmptyOrMissingQuery()
    {
        Assert.AreEqual(0, SimulatorLink.ParseQuery(null).Count);
        Assert.AreEqual(0, SimulatorLink.ParseQuery("").Count);
        Assert.AreEqual(0, SimulatorLink.ParseQuery("?").Count);
    }

    [TestMethod]
    public void BuildQuery_RoundTripsThroughParseQuery()
    {
        var built = SimulatorLink.BuildQuery(
        [
            new("coin", "ETHUSDT"),
            new("range", "3 M&more"),
            new("fee", "0.1"),
        ]);

        Assert.AreEqual("?coin=ETHUSDT&range=3%20M%26more&fee=0.1", built);

        var parsed = SimulatorLink.ParseQuery(built);
        Assert.AreEqual("3 M&more", parsed["range"]);
    }

    [TestMethod]
    public void Numbers_ReadInvariantTextAndIgnoreInvalidValues()
    {
        var query = SimulatorLink.ParseQuery("?fee=0.25&fast=20.5&slow=50&bad=abc");

        Assert.AreEqual(0.25m, SimulatorLink.Decimal(query, "fee"));
        Assert.IsNull(SimulatorLink.Int(query, "fast"));
        Assert.AreEqual(50, SimulatorLink.Int(query, "slow"));
        Assert.IsNull(SimulatorLink.Decimal(query, "bad"));
        Assert.IsNull(SimulatorLink.Decimal(query, "missing"));
    }

    [TestMethod]
    public void Format_UsesADotAsDecimalSeparator()
    {
        Assert.AreEqual("1000.5", SimulatorLink.Format(1000.5m));
    }
}
