using System.Globalization;

namespace CryptoDashboard.Components;

/// <summary>The number formats and colour rules of the live price page and its components.</summary>
public static class LiveFormat
{
    // Trend colours, the same green and red as the candle charts.
    public const string UpColor = "#1d7a35";
    public const string DownColor = "#c62828";
    public const string FlatColor = "#1565d8";

    /// <summary>A number for CSS and SVG, always with a dot as the decimal separator whatever the language.</summary>
    public static string Invariant(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Price text: whole numbers keep two decimals, small prices keep the significant digits.</summary>
    public static string FormatPrice(decimal price) =>
        price.ToString(price >= 1 ? "#,0.00######" : "0.########", CultureInfo.InvariantCulture);

    public static string SignedPrice(decimal value) =>
        value.ToString("+#,0.########;-#,0.########;0", CultureInfo.InvariantCulture);

    public static string SignedPercent(decimal? fraction) =>
        fraction is null ? "" : $"({fraction.Value.ToString("+0.000%;-0.000%;0.000%", CultureInfo.InvariantCulture)})";

    public static string PercentText(decimal? fraction) =>
        fraction is null ? "n/a" : fraction.Value.ToString("+0.00%;-0.00%;0.00%", CultureInfo.InvariantCulture);

    /// <summary>The colour of a move: green up, red down, muted when the price did not move.</summary>
    public static string ColorClass(int sign) =>
        sign switch
        {
            > 0 => "text-success",
            < 0 => "text-danger",
            _ => "text-muted",
        };

    public static string IconFor(int sign) =>
        sign switch
        {
            > 0 => "up",
            < 0 => "down",
            _ => "flat",
        };

    /// <summary>The flash that runs once when a price moves. The element is keyed by the tick, so each tick replays it.</summary>
    public static string FlashClass(int sign) =>
        sign switch
        {
            > 0 => "live-flash-up",
            < 0 => "live-flash-down",
            _ => "",
        };

    public static string TrendClass(int sign, string prefix) =>
        sign switch
        {
            > 0 => prefix + "up",
            < 0 => prefix + "down",
            _ => prefix + "flat",
        };

    public static string TrendColor(int sign) =>
        sign switch
        {
            > 0 => UpColor,
            < 0 => DownColor,
            _ => FlatColor,
        };

    /// <summary>
    /// A price axis format with enough decimals for the spacing of its ticks, so a coin priced at 0.00001234
    /// is not labelled as zeros, while a coin priced at 60,000 keeps two decimals.
    /// </summary>
    public static string PriceAxisFormat(decimal low, decimal high)
    {
        // The axis shows about five ticks across the visible range.
        var step = high > low ? (high - low) / 5m : high;
        if (step <= 0)
        {
            return "#,##0.00";
        }

        var decimals = step >= 1
            ? 2
            : Math.Clamp(1 - (int)Math.Floor(Math.Log10((double)step)), 2, 10);
        return "#,##0." + new string('0', decimals);
    }
}
