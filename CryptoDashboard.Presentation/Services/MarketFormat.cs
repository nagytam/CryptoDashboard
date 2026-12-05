using System.Globalization;

namespace CryptoDashboard.Services;

/// <summary>The number formats of the market pages: US dollars, billions, and signed percent changes, in the current culture.</summary>
public static class MarketFormat
{
    public static string Usd(decimal value, string format = "#,##0.00") =>
        "$" + value.ToString(format, CultureInfo.CurrentCulture);

    public static string Billions(decimal value) =>
        "$" + (value / 1_000_000_000m).ToString("#,##0.00", CultureInfo.CurrentCulture) + " B";

    public static string Percent(decimal? value) =>
        value is { } number ? number.ToString("+0.0;-0.0;0.0", CultureInfo.CurrentCulture) + " %" : "–";

    public static string Number(decimal value, string format = "#,##0") =>
        value.ToString(format, CultureInfo.CurrentCulture);
}
