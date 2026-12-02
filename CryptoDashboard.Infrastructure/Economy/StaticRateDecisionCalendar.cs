using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Infrastructure.Economy;

/// <summary>
/// The rate decision dates, kept in the code because the central banks publish them as calendars and no feed exists.
/// Each date is the day the decision is announced. Update the lists when a bank publishes a new calendar.
/// </summary>
public sealed class StaticRateDecisionCalendar : IRateDecisionCalendar
{
    public StaticRateDecisionCalendar()
        : this(Dates)
    {
    }

    /// <summary>Builds a calendar from the given decisions. Used by the tests.</summary>
    public StaticRateDecisionCalendar(IEnumerable<RateDecision> decisions)
    {
        Decisions = decisions.OrderBy(decision => decision.Date).ThenBy(decision => decision.Bank.Name, StringComparer.Ordinal).ToList();
    }

    public IReadOnlyList<RateDecision> Decisions { get; }

    /// <summary>
    /// The Federal Reserve's October 2027 meeting is a strategy meeting with no rate decision, so it is left out.
    /// Not confirmed by the bank's own page when the list was written, so check them against it: the Federal Reserve's
    /// 9 December 2026 date, the Bank of England's 17 December 2026 date and its 16 September, 4 November and
    /// 16 December 2027 dates (these three from third-party calendars).
    /// </summary>
    private static readonly IReadOnlyList<RateDecision> Dates =
    [
        // Federal Reserve: the decision is announced on the second day of each meeting.
        new(CentralBanks.FederalReserve, new DateOnly(2026, 12, 9)),
        new(CentralBanks.FederalReserve, new DateOnly(2027, 1, 27)),
        new(CentralBanks.FederalReserve, new DateOnly(2027, 3, 17)),
        new(CentralBanks.FederalReserve, new DateOnly(2027, 4, 28)),
        new(CentralBanks.FederalReserve, new DateOnly(2027, 6, 9)),
        new(CentralBanks.FederalReserve, new DateOnly(2027, 7, 28)),
        new(CentralBanks.FederalReserve, new DateOnly(2027, 9, 15)),
        new(CentralBanks.FederalReserve, new DateOnly(2027, 11, 17)),

        // Bank of England: a Thursday announcement at 12:00 London time.
        new(CentralBanks.BankOfEngland, new DateOnly(2026, 12, 17)),
        new(CentralBanks.BankOfEngland, new DateOnly(2027, 2, 4)),
        new(CentralBanks.BankOfEngland, new DateOnly(2027, 3, 18)),
        new(CentralBanks.BankOfEngland, new DateOnly(2027, 4, 29)),
        new(CentralBanks.BankOfEngland, new DateOnly(2027, 6, 17)),
        new(CentralBanks.BankOfEngland, new DateOnly(2027, 7, 29)),
        new(CentralBanks.BankOfEngland, new DateOnly(2027, 9, 16)),
        new(CentralBanks.BankOfEngland, new DateOnly(2027, 11, 4)),
        new(CentralBanks.BankOfEngland, new DateOnly(2027, 12, 16)),

        // Swiss National Bank: the quarterly monetary policy assessments.
        new(CentralBanks.SwissNationalBank, new DateOnly(2026, 12, 10)),
        new(CentralBanks.SwissNationalBank, new DateOnly(2027, 3, 18)),
        new(CentralBanks.SwissNationalBank, new DateOnly(2027, 6, 24)),
        new(CentralBanks.SwissNationalBank, new DateOnly(2027, 9, 23)),
        new(CentralBanks.SwissNationalBank, new DateOnly(2027, 12, 16)),

        // European Central Bank: the decision is announced on the second day of each meeting, from the ECB calendar.
        new(CentralBanks.EuropeanCentralBank, new DateOnly(2026, 12, 17)),
        new(CentralBanks.EuropeanCentralBank, new DateOnly(2027, 2, 4)),
        new(CentralBanks.EuropeanCentralBank, new DateOnly(2027, 3, 18)),
        new(CentralBanks.EuropeanCentralBank, new DateOnly(2027, 4, 29)),
        new(CentralBanks.EuropeanCentralBank, new DateOnly(2027, 6, 10)),
        new(CentralBanks.EuropeanCentralBank, new DateOnly(2027, 7, 22)),
        new(CentralBanks.EuropeanCentralBank, new DateOnly(2027, 9, 9)),
        new(CentralBanks.EuropeanCentralBank, new DateOnly(2027, 10, 28)),
        new(CentralBanks.EuropeanCentralBank, new DateOnly(2027, 12, 16)),
    ];
}
