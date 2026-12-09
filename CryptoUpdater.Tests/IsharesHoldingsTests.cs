using CryptoUpdater.Market;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class IsharesHoldingsTests
{
    private const string Sample =
        "iShares Bitcoin Trust ETF\r\n" +
        "Fund Holdings as of,\"Dec 08, 2026\"\r\n" +
        "Inception Date,\"Jan 05, 2024\"\r\n" +
        "Shares Outstanding,\"1,249,560,000.00\"\r\n" +
        "Stock,\"-\"\r\n" +
        "\r\n" +
        "Ticker,Name,Sector,Asset Class,Market Value,Weight (%),Notional Value,Quantity,Market Currency,Accrual Date\r\n" +
        "\"BTC\",\"BITCOIN\",\"-\",\"Alternative\",\"32,855,507,750.20\",\"100.00\",\"32,855,507,750.20\",\"709,843.27630\",\"BTC\",\"-\"\r\n" +
        "\"USD\",\"USD CASH\",\"-\",\"Cash\",\"45,091.15\",\"0.00\",\"45,091.15\",\"45,091.15000\",\"USD\",\"-\"\r\n" +
        "\r\n" +
        "\"The content contained herein is owned or licensed by BlackRock.\"\r\n";

    [TestMethod]
    public void Parse_ReadsTheAsOfDayTheSharesAndTheBitcoinHeld()
    {
        var snapshot = IsharesHoldings.Parse(Sample);

        Assert.AreEqual(new DateOnly(2026, 12, 8), snapshot.AsOf);
        Assert.AreEqual(1_249_560_000m, snapshot.SharesOutstanding);
        Assert.AreEqual(709_843.27630m, snapshot.BitcoinHeld);
    }

    [TestMethod]
    public void Parse_IgnoresAByteOrderMark()
    {
        var snapshot = IsharesHoldings.Parse("﻿" + Sample);

        Assert.AreEqual(new DateOnly(2026, 12, 8), snapshot.AsOf);
    }

    [TestMethod]
    public void Parse_ThrowsWhenTheBitcoinRowIsMissing()
    {
        var withoutBitcoin = string.Join('\n', Sample.Split('\n').Where(line => !line.StartsWith("\"BTC\"", StringComparison.Ordinal)));

        Assert.ThrowsExactly<FormatException>(() => IsharesHoldings.Parse(withoutBitcoin));
    }

    [TestMethod]
    public void SplitLine_HonoursQuotesAndDoubledQuotes()
    {
        CollectionAssert.AreEqual(new[] { "a,b", "c", "say \"hi\"", "" }, IsharesHoldings.SplitLine("\"a,b\",c,\"say \"\"hi\"\"\","));
    }
}
