using System.Globalization;

namespace CryptoUpdater;

/// <summary>
/// Wraps a candle source whose prices are in another currency (a Swiss stock is quoted in francs) and gives the candles in
/// US dollars, so every stock file is in the same currency. Each day's open, high, low and close are converted at that
/// day's rate; the volume is a number of shares and is kept as it is.
/// </summary>
internal sealed class CurrencyConvertedCandleSource(ICandleSource inner, string currency, FxRates rates) : ICandleSource
{
    public string Name => inner.Name;

    public bool TradesEveryDay => inner.TradesEveryDay;

    public DateOnly? EarliestDay(string symbol) => inner.EarliestDay(symbol);

    public bool Lists(string symbol) => inner.Lists(symbol);

    public async Task<List<(DateOnly Date, string Line)>> FetchAsync(string symbol, DateOnly from, DateOnly to)
    {
        var candles = await inner.FetchAsync(symbol, from, to);
        return candles.Select(candle => (candle.Date, Convert(candle.Date, candle.Line))).ToList();
    }

    // The line is "Date;Open;High;Low;Close;Volume"; the four prices are at positions 1 to 4.
    private string Convert(DateOnly date, string line)
    {
        var parts = line.Split(';');
        var rate = rates.UsdPerUnit(currency, date);
        for (var i = 1; i <= 4; i++)
        {
            parts[i] = Scale(parts[i], rate);
        }

        return string.Join(';', parts);
    }

    private static string Scale(string text, decimal rate)
    {
        var value = decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture) * rate;
        return value.ToString("0.############################", CultureInfo.InvariantCulture);
    }
}
