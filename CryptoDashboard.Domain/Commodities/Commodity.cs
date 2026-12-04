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
        new("OIL", "CL=F", "Crude oil (WTI)", "barrel", "USD"),
        new("BRENT", "BZ=F", "Brent crude oil", "barrel", "USD"),
        new("NATGAS", "NG=F", "Natural gas", "MMBtu", "USD"),
        new("GOLD", "GC=F", "Gold", "troy ounce", "USD"),
        new("SILVER", "SI=F", "Silver", "troy ounce", "USD"),
        new("COPPER", "HG=F", "Copper", "pound", "USD"),
        new("PLATINUM", "PL=F", "Platinum", "troy ounce", "USD"),
        new("PALLADIUM", "PA=F", "Palladium", "troy ounce", "USD"),
        new("CORN", "ZC=F", "Corn", "bushel", "USD cents"),
        new("WHEAT", "ZW=F", "Wheat", "bushel", "USD cents"),
    ];

    public static Commodity Get(string code) =>
        All.FirstOrDefault(commodity => commodity.Code == code)
        ?? throw new ArgumentOutOfRangeException(nameof(code), code, "Unknown commodity.");
}
