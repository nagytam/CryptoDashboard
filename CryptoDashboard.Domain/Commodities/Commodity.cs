namespace CryptoDashboard.Domain.Commodities;

/// <summary>
/// A commodity the dashboard follows. <see cref="YahooSymbol"/> is the front-month futures contract on Yahoo Finance, so
/// the series rolls to the next contract at each expiry and is a continuous series of futures prices, not of spot.
/// </summary>
public sealed record Commodity(string Code, string YahooSymbol, string Name, string Unit, string Currency);

public static class CommodityCatalog
{
    public static readonly IReadOnlyList<Commodity> All =
    [
        new("GOLD", "GC=F", "Gold", "troy ounce", "USD"),
        new("SILVER", "SI=F", "Silver", "troy ounce", "USD"),
        new("OIL", "CL=F", "Crude oil (WTI)", "barrel", "USD"),
    ];

    public static Commodity Get(string code) =>
        All.FirstOrDefault(commodity => commodity.Code == code)
        ?? throw new ArgumentOutOfRangeException(nameof(code), code, "Unknown commodity.");
}
