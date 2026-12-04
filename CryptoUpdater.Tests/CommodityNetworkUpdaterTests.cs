using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class CommodityNetworkUpdaterTests
{
    [TestMethod]
    public void Validator_AcceptsAConfirmedLargeMove_ButNotOneOnAnotherDayOrSymbol()
    {
        var rows = Rows(new DateOnly(2018, 12, 19), 128.448m, new DateOnly(2018, 12, 20), 194.231m);
        CandleValidator.Validate("Yahoo", "BCHUSDT", rows, [new DateOnly(2018, 12, 20)]);

        var unlisted = Rows(new DateOnly(2018, 12, 19), 128.448m, new DateOnly(2018, 12, 20), 194.231m);
        Assert.ThrowsExactly<InvalidOperationException>(() => CandleValidator.Validate("Yahoo", "ETHUSDT", unlisted, [new DateOnly(2018, 12, 20)]));
    }

    [TestMethod]
    public void Coinbase_DoesNotListTron_ButListsTheOthers()
    {
        var coinbase = new CoinbaseCandleSource(new HttpClient());

        Assert.IsFalse(coinbase.Lists("TRXUSDT"));
        Assert.IsTrue(coinbase.Lists("BCHUSDT"));
        Assert.IsTrue(coinbase.Lists("LTCUSDT"));
    }

    private static SortedDictionary<DateOnly, string> Rows(DateOnly first, decimal firstClose, DateOnly second, decimal secondClose)
    {
        var rows = new SortedDictionary<DateOnly, string>();
        rows[first] = Line(first, firstClose);
        rows[second] = Line(second, secondClose);
        return rows;
    }

    private static string Line(DateOnly date, decimal close) =>
        $"{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)};{close.ToString(CultureInfo.InvariantCulture)};{close.ToString(CultureInfo.InvariantCulture)};{close.ToString(CultureInfo.InvariantCulture)};{close.ToString(CultureInfo.InvariantCulture)};1";
}
