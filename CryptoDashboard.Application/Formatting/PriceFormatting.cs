using System.Globalization;

namespace CryptoDashboard.Application.Formatting;

/// <summary>Number and date text shared by the assistant's answers and the dashboard.</summary>
public static class PriceFormatting
{
    public static string Price(decimal value) =>
        // The size is judged by the absolute value, so a loss keeps the same grouping and decimals as a gain.
        Math.Abs(value) >= 1
            ? value.ToString("#,##0.00", CultureInfo.InvariantCulture)
            : value.ToString("0.0000##", CultureInfo.InvariantCulture);

    public static string Percent(decimal? percent)
    {
        if (percent is not { } value)
        {
            return "n/a";
        }

        var sign = value >= 0 ? "+" : "";
        return sign + value.ToString("0.00", CultureInfo.InvariantCulture) + "%";
    }

    public static string Volume(decimal value) => value.ToString("N0", CultureInfo.InvariantCulture);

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
        return scaled.ToString(digits, CultureInfo.InvariantCulture) + suffix;
    }

    public static string Quantity(decimal value) => value.ToString("#,##0.########", CultureInfo.InvariantCulture);

    public static string Date(DateOnly value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
