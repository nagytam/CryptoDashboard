using CryptoDashboard.Components;
using CryptoDashboard.Localization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class SimulatorValidationTests
{
    private static readonly DateOnly First = new(2020, 1, 1);
    private static readonly DateOnly Latest = new(2026, 1, 1);

    private static SimulatorFieldValues Valid(StrategyKind strategy = StrategyKind.SmaCrossover) => new(
        Investment: 1000m, FeePercent: 0.1m, Strategy: strategy,
        FastPeriod: 20, SlowPeriod: 50, RsiPeriod: 14, Oversold: 30m, Overbought: 70m,
        FromUnreadable: false, ToUnreadable: false, From: null, To: null,
        FirstCandle: First, LatestCandle: Latest);

    [TestInitialize]
    public void English() => Languages.Apply("en");

    [TestMethod]
    public void ValidInputs_HaveNoErrors()
    {
        Assert.AreEqual(0, SimulatorValidation.FieldErrors(Valid()).Count);
        Assert.AreEqual(0, SimulatorValidation.FieldErrors(Valid(StrategyKind.RsiMeanReversion)).Count);
    }

    [TestMethod]
    public void Investment_MustBeAboveZero()
    {
        var errors = SimulatorValidation.FieldErrors(Valid() with { Investment = 0 });

        Assert.AreEqual("Enter an amount above zero.", errors["sim-investment"]);
    }

    [TestMethod]
    [DataRow(-0.1, false)]
    [DataRow(0, true)]
    [DataRow(99, true)]
    [DataRow(99.1, false)]
    public void Fee_IsAcceptedFromZeroTo99(double fee, bool accepted)
    {
        var errors = SimulatorValidation.FieldErrors(Valid() with { FeePercent = (decimal)fee });

        Assert.AreEqual(accepted, !errors.ContainsKey("sim-fee"));
    }

    [TestMethod]
    public void SmaCrossover_SlowMustBeLongerThanFast()
    {
        var errors = SimulatorValidation.FieldErrors(Valid() with { FastPeriod = 50, SlowPeriod = 50 });

        Assert.AreEqual("The slow average must be longer than the fast average.", errors["sim-slow"]);
    }

    [TestMethod]
    public void SmaCrossover_SlowPeriodBelowTwo_IsReportedBeforeTheOrderCheck()
    {
        var errors = SimulatorValidation.FieldErrors(Valid() with { FastPeriod = 1, SlowPeriod = 1 });

        Assert.AreEqual("Enter at least 2 days.", errors["sim-slow"]);
    }

    [TestMethod]
    public void SmaCrossover_IgnoresTheRsiFields()
    {
        var errors = SimulatorValidation.FieldErrors(Valid() with { Oversold = 0, Overbought = 0 });

        Assert.IsFalse(errors.ContainsKey("sim-oversold"));
        Assert.IsFalse(errors.ContainsKey("sim-overbought"));
    }

    [TestMethod]
    public void Rsi_BuyLevelMustBeBelowSellLevel()
    {
        var errors = SimulatorValidation.FieldErrors(Valid(StrategyKind.RsiMeanReversion) with { Oversold = 70, Overbought = 70 });

        Assert.AreEqual("Sell above RSI must be higher than buy below RSI.", errors["sim-overbought"]);
    }

    [TestMethod]
    public void Rsi_OutOfRangeLevelIsReportedOnItsOwn()
    {
        var errors = SimulatorValidation.FieldErrors(Valid(StrategyKind.RsiMeanReversion) with { Oversold = 0, Overbought = 70 });

        Assert.AreEqual("Enter a value from 1 to 99.", errors["sim-oversold"]);
        Assert.IsFalse(errors.ContainsKey("sim-overbought"));
    }

    [TestMethod]
    public void Rsi_PeriodBelowTwo_IsRejected()
    {
        var errors = SimulatorValidation.FieldErrors(Valid(StrategyKind.RsiMeanReversion) with { RsiPeriod = 1 });

        Assert.AreEqual("Enter at least 2 days.", errors["sim-rsi-period"]);
    }

    [TestMethod]
    public void UnreadableDateText_IsReportedAsAnIncompleteDate()
    {
        var errors = SimulatorValidation.FieldErrors(Valid() with { FromUnreadable = true, ToUnreadable = true });

        Assert.AreEqual("Enter a complete date.", errors["sim-from"]);
        Assert.AreEqual("Enter a complete date.", errors["sim-to"]);
    }

    [TestMethod]
    public void DateBeforeTheFirstCandle_IsOutOfRange()
    {
        var errors = SimulatorValidation.FieldErrors(Valid() with { From = new DateOnly(2019, 12, 31) });

        Assert.AreEqual("Choose a date from 2020-01-01 to 2026-01-01.", errors["sim-from"]);
    }

    [TestMethod]
    public void DateAfterTheLatestCandle_IsOutOfRange()
    {
        var errors = SimulatorValidation.FieldErrors(Valid() with { To = new DateOnly(2026, 1, 2) });

        Assert.AreEqual("Choose a date from 2020-01-01 to 2026-01-01.", errors["sim-to"]);
    }

    [TestMethod]
    public void ToDateBeforeFromDate_IsRejected()
    {
        var errors = SimulatorValidation.FieldErrors(Valid() with
        {
            From = new DateOnly(2023, 6, 1),
            To = new DateOnly(2023, 5, 1),
        });

        Assert.AreEqual("The To date is before the From date.", errors["sim-to"]);
    }

    [TestMethod]
    public void NoCandles_SkipsTheDateRangeCheck()
    {
        var errors = SimulatorValidation.FieldErrors(Valid() with
        {
            From = new DateOnly(1900, 1, 1),
            FirstCandle = null,
            LatestCandle = null,
        });

        Assert.IsFalse(errors.ContainsKey("sim-from"));
    }
}
