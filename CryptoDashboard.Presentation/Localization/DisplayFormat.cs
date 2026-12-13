using System.Globalization;
using CryptoDashboard.Application.Formatting;

namespace CryptoDashboard.Localization;

/// <summary>
/// Number text for the pages, in the language the visitor chose: 1,234.56 in English and 1.234,56 in German.
/// Only the display uses it. The price inputs and the assistant keep the invariant notation of
/// <see cref="PriceFormatting"/>. Dates stay in ISO form (see <see cref="PriceFormatting.Date"/>), and the amounts stay in USD.
/// </summary>
public static class DisplayFormat
{
    /// <summary>The number notation of the current UI language.</summary>
    private static NumberFormatInfo Numbers => CultureInfo.CurrentUICulture.NumberFormat;

    /// <summary>A price. The size is judged by the absolute value, so a loss keeps the same grouping and decimals as a gain.</summary>
    public static string Price(decimal value) =>
        Math.Abs(value) >= 1
            ? value.ToString("#,##0.00", Numbers)
            : value.ToString("0.0000##", Numbers);

    public static string Percent(decimal? percent)
    {
        if (percent is not { } value)
        {
            return Loc.T("n/a");
        }

        var sign = value >= 0 ? "+" : "";
        return sign + value.ToString("0.00", Numbers) + "%";
    }

    public static string Volume(decimal value) => value.ToString("N0", Numbers);

    /// <summary>A number with two decimals, or the given number of them, in the UI language.</summary>
    public static string Fixed(decimal value, int decimals = 2) =>
        value.ToString("N" + decimals, Numbers);

    /// <summary>A large USD amount with a unit suffix, e.g. 1.23T, 456.7B, 12.3M.</summary>
    public static string Compact(decimal value)
    {
        var (scaled, suffix) = Math.Abs(value) switch
        {
            >= 1_000_000_000_000m => (value / 1_000_000_000_000m, "T"),
            >= 1_000_000_000m => (value / 1_000_000_000m, "B"),
            >= 1_000_000m => (value / 1_000_000m, "M"),
            _ => (value, ""),
        };

        var digits = suffix.Length == 0 ? "#,##0" : "#,##0.00";
        return scaled.ToString(digits, Numbers) + suffix;
    }

    public static string Quantity(decimal value) => value.ToString("#,##0.########", Numbers);
}
