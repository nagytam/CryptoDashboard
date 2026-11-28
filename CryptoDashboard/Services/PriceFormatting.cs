using System.Globalization;

namespace CryptoDashboard.Services;

/// <summary>Number formatting shared by the dashboard and the coin detail page.</summary>
public static class PriceFormatting
{
    public static string Price(decimal value) =>
        value >= 1
            ? value.ToString("#,##0.00", CultureInfo.InvariantCulture)
            : value.ToString("0.0000##", CultureInfo.InvariantCulture);

    public static string Percent(decimal? percent) =>
        percent is null
            ? "n/a"
            : (percent >= 0 ? "+" : "") + percent.Value.ToString("0.00", CultureInfo.InvariantCulture) + "%";

    public static string ChangeClass(decimal? percent) =>
        percent is null ? "text-muted" : percent >= 0 ? "text-success" : "text-danger";

    public static string Volume(decimal value) => value.ToString("N0", CultureInfo.InvariantCulture);

    public static string Quantity(decimal value) => value.ToString("#,##0.########", CultureInfo.InvariantCulture);

    /// <summary>Turns a trading pair such as "BTCUSDT" into the coin symbol "BTC".</summary>
    public static string CoinSymbol(string pair) => pair.Replace("USDT", "");

    public static string Date(DateOnly value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
