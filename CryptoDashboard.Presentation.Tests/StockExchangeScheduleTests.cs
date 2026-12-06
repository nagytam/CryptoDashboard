using CryptoDashboard.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class StockExchangeScheduleTests
{
    private static readonly StockExchange NewYork = new("NYSE", "New York", "US", StockExchangeRegion.Americas, 1m);
    private static readonly StockExchange Riyadh = new("Tadawul", "Riyadh", "SA", StockExchangeRegion.Emea, 1m);

    [TestMethod]
    public void Catalog_EveryExchangeHasATradingSession()
    {
        var missing = StockExchangeCatalog.Exchanges
            .Where(exchange => StockExchangeSchedule.SessionOf(exchange) is null)
            .Select(exchange => exchange.Name)
            .ToArray();

        CollectionAssert.AreEqual(Array.Empty<string>(), missing);
    }

    [TestMethod]
    public void Evaluate_DuringTheSession_IsOpenUntilTheClose()
    {
        // Wednesday 10:00 in New York (UTC-5).
        var state = StockExchangeSchedule.Evaluate(NewYork, new DateTimeOffset(2026, 12, 9, 15, 0, 0, TimeSpan.Zero));

        Assert.IsNotNull(state);
        Assert.IsTrue(state.IsOpen);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 9, 21, 0, 0, TimeSpan.Zero), state.CloseAt);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 8, 21, 0, 0, TimeSpan.Zero), state.LastClose);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 10, 14, 30, 0, TimeSpan.Zero), state.NextOpen);
    }

    [TestMethod]
    public void Evaluate_OnTheWeekend_IsClosedSinceTheFridayCloseAndOpensOnMonday()
    {
        // Saturday 12:00 UTC.
        var state = StockExchangeSchedule.Evaluate(NewYork, new DateTimeOffset(2026, 12, 12, 12, 0, 0, TimeSpan.Zero));

        Assert.IsNotNull(state);
        Assert.IsFalse(state.IsOpen);
        Assert.IsNull(state.CloseAt);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 11, 21, 0, 0, TimeSpan.Zero), state.LastClose);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 14, 14, 30, 0, TimeSpan.Zero), state.NextOpen);
    }

    [TestMethod]
    public void Evaluate_BeforeTheOpen_IsClosedAndOpensLaterThatDay()
    {
        // Wednesday 08:00 in New York.
        var state = StockExchangeSchedule.Evaluate(NewYork, new DateTimeOffset(2026, 12, 9, 13, 0, 0, TimeSpan.Zero));

        Assert.IsNotNull(state);
        Assert.IsFalse(state.IsOpen);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 9, 14, 30, 0, TimeSpan.Zero), state.NextOpen);
    }

    [TestMethod]
    public void Evaluate_SundayToThursdayMarket_IsClosedOnFridayAndOpenOnSunday()
    {
        // Friday 11:00 in Riyadh (UTC+3): the market is closed.
        var friday = StockExchangeSchedule.Evaluate(Riyadh, new DateTimeOffset(2026, 12, 11, 8, 0, 0, TimeSpan.Zero));

        Assert.IsNotNull(friday);
        Assert.IsFalse(friday.IsOpen);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero), friday.LastClose);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 13, 7, 0, 0, TimeSpan.Zero), friday.NextOpen);
    }

    [TestMethod]
    public void FormatLocal_ShowsTheDayAndTimeInTheExchangeZone()
    {
        var session = StockExchangeSchedule.SessionOf(NewYork)!;

        var text = StockExchangeSchedule.FormatLocal(new DateTimeOffset(2026, 12, 9, 21, 0, 0, TimeSpan.Zero), session);

        StringAssert.Contains(text, "16:00");
    }

    [TestMethod]
    public void HoursOf_IsTheLocalSessionInHoursAndMinutes()
    {
        Assert.AreEqual("09:30–16:00", StockExchangeSchedule.HoursOf(StockExchangeSchedule.SessionOf(NewYork)!));
    }
}
