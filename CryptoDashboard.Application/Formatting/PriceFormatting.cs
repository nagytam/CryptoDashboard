using System.Globalization;

namespace CryptoDashboard.Application.Formatting;

/// <summary>Number and date text shared by the assistant's answers and the dashboard.</summary>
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

    public static string Volume(decimal value) => value.ToString("N0", CultureInfo.InvariantCulture);

    public static string Quantity(decimal value) => value.ToString("#,##0.########", CultureInfo.InvariantCulture);

    public static string Date(DateOnly value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
