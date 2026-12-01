using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class RealtimeSourcesTests
{
    [TestMethod]
    public void Each_realtime_source_names_the_currency_its_feed_quotes_in()
    {
        Assert.AreEqual("USDT", RealtimeSources.Binance.Quote);
        Assert.AreEqual("USD", RealtimeSources.Coinbase.Quote);
        Assert.AreEqual("USD", RealtimeSources.Kraken.Quote);
    }
}
