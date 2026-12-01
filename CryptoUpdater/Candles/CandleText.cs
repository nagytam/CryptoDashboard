using System.Globalization;

namespace CryptoUpdater;

/// <summary>Formatting shared by the candle sources.</summary>
internal static class CandleText
{
    // Binance and Coinbase send prices as decimal text, such as "59923.10000000" or a JSON number. A decimal keeps its
    // trailing zeros, so the value is formatted with optional digits: "59923.1". The format never uses an exponent.
    public static string FormatDecimalText(string? text) =>
        decimal.Parse(text ?? throw new InvalidOperationException("A candle has no value."),
            NumberStyles.Float, CultureInfo.InvariantCulture).ToString("0.############################", CultureInfo.InvariantCulture);
}
