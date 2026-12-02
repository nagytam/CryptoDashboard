namespace CryptoDashboard.Domain.Economy;

/// <summary>A central bank whose policy rate decisions are listed in the economic calendar.</summary>
public sealed record CentralBank(string Name, string Url);

/// <summary>A day on which a central bank announces its policy rate decision.</summary>
public sealed record RateDecision(CentralBank Bank, DateOnly Date);

/// <summary>The central banks of the economic calendar, with the page that publishes their meeting dates.</summary>
public static class CentralBanks
{
    public static readonly CentralBank FederalReserve = new("US Federal Reserve", "https://www.federalreserve.gov/monetarypolicy/fomccalendars.htm");

    public static readonly CentralBank BankOfEngland = new("Bank of England", "https://www.bankofengland.co.uk/monetary-policy/upcoming-mpc-dates");

    public static readonly CentralBank SwissNationalBank = new("Swiss National Bank", "https://www.snb.ch/en/the-snb/mandates-goals/monetary-policy/decisions");

    public static readonly CentralBank EuropeanCentralBank = new("European Central Bank", "https://www.ecb.europa.eu/press/calendars/mgcgc/html/index.en.html");

    public static readonly IReadOnlyList<CentralBank> All = [FederalReserve, BankOfEngland, SwissNationalBank, EuropeanCentralBank];
}
