using CryptoDashboard.Infrastructure.Treasuries;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class EmbeddedBitcoinTreasuryTests
{
    [TestMethod]
    public void Companies_HaveOrderedDaysAndNonNegativeHoldings()
    {
        var history = new EmbeddedBitcoinTreasuryCompanies().History;

        Assert.IsTrue(history.Count > 100);
        // A company that has sold all its bitcoin is listed with zero holdings, so zero is allowed.
        Assert.IsTrue(history.All(row => row.Holdings >= 0m && row.Symbol.Length > 0 && row.Name.Length > 0));
        Assert.IsTrue(history.Any(row => row.Symbol == "MSTR.US" && row.Holdings > 800_000m));
        Assert.IsTrue(history.Zip(history.Skip(1)).All(pair => pair.First.Date <= pair.Second.Date));
    }
}
