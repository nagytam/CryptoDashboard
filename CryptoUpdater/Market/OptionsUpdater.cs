using System.Text.Json;
using CryptoDashboard.Domain.Derivatives;

namespace CryptoUpdater.Market;

/// <summary>
/// The options market of BTC and ETH from Deribit, in options/Options.txt.gz: one row per currency and day, written from the
/// order book at the time of the run, so a later run of the same day replaces the row. Rows:
/// Date;Currency;SpotUsd;CallOpenInterestUsd;PutOpenInterestUsd;CallVolumeUsd;PutVolumeUsd;ImpliedVolatility30d
/// </summary>
internal sealed class OptionsUpdater(HttpClient http)
{
    public const string Header = "Date;Currency;SpotUsd;CallOpenInterestUsd;PutOpenInterestUsd;CallVolumeUsd;PutVolumeUsd;ImpliedVolatility30d";

    private const int Columns = 8;
    private static readonly string[] Currencies = ["BTC", "ETH"];
    private const string BookSummaryUrl = "https://www.deribit.com/api/v2/public/get_book_summary_by_currency";

    /// <summary>Returns whether the file changed, and how many currencies failed. A failed currency keeps its stored row.</summary>
    public async Task<(bool Changed, int Failures)> UpdateAsync(string path, DateOnly today)
    {
        var table = new TableFile(path, Header, keyColumns: 2, Columns);
        table.Load();
        var failures = 0;
        foreach (var currency in Currencies)
        {
            try
            {
                using var book = await MarketHttp.GetJsonAsync(http, $"{BookSummaryUrl}?currency={currency}&kind=option");
                table.Set(Row(today, currency, book.RootElement.GetProperty("result")));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[options] {currency} failed: {ex.Message}");
                failures++;
            }
        }

        var changed = await table.SaveAsync();
        Console.WriteLine($"[options] {today:yyyy-MM-dd}, changed: {changed} -> {path}");
        return (changed, failures);
    }

    /// <summary>
    /// One row from the order book of a currency. The open interest is in the underlying, so it is valued at the price each option
    /// was quoted at. The volume is already in US dollars. Instruments with a name that is not an option are skipped.
    /// </summary>
    internal static string[] Row(DateOnly today, string currency, JsonElement book)
    {
        decimal callOi = 0m, putOi = 0m, callVolume = 0m, putVolume = 0m, spotSum = 0m;
        var spotCount = 0;
        var quotes = new List<OptionQuote>();

        foreach (var item in book.EnumerateArray())
        {
            var instrument = OptionInstrument.Parse(item.GetProperty("instrument_name").GetString() ?? string.Empty);
            if (instrument is null)
            {
                continue;
            }

            var underlying = MarketHttp.Number(item, "underlying_price");
            if (underlying > 0m)
            {
                spotSum += underlying;
                spotCount++;
            }

            var openInterestUsd = MarketHttp.Number(item, "open_interest") * underlying;
            var volumeUsd = MarketHttp.Number(item, "volume_usd");
            if (instrument.IsCall)
            {
                callOi += openInterestUsd;
                callVolume += volumeUsd;
            }
            else
            {
                putOi += openInterestUsd;
                putVolume += volumeUsd;
            }

            quotes.Add(new OptionQuote(instrument, MarketHttp.Number(item, "mark_iv"), underlying));
        }

        var spot = spotCount == 0 ? 0m : spotSum / spotCount;
        var iv = OptionsMarket.ThirtyDayAtmVolatility(quotes, today, spot);
        return
        [
            TableFile.Cell(today),
            TableFile.Cell(currency),
            TableFile.Cell(spot),
            TableFile.Cell(callOi),
            TableFile.Cell(putOi),
            TableFile.Cell(callVolume),
            TableFile.Cell(putVolume),
            TableFile.Cell(iv),
        ];
    }
}
