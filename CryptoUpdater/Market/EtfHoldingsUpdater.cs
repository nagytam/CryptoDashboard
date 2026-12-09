namespace CryptoUpdater.Market;

/// <summary>
/// The daily holdings of the spot Bitcoin ETFs whose issuers publish them as a file, in <c>etf/SpotBitcoinEtfHoldings.txt.gz</c>:
/// the shares outstanding and the bitcoin each fund holds, keyed by the day of the issuer's report (not the day of the run).
/// The net flow of a fund is the change between two reports. Only funds with a source listed in <see cref="Issuers"/> are
/// stored; the others keep no rows until one is added. Rows: <c>Date;Ticker;SharesOutstanding;BitcoinHeld</c>.
/// </summary>
internal sealed class EtfHoldingsUpdater(HttpClient http)
{
    public const string Header = "Date;Ticker;SharesOutstanding;BitcoinHeld";

    /// <summary>The funds with a holdings file, by ticker and address. BlackRock's iShares Bitcoin Trust (IBIT) publishes its holdings as CSV.</summary>
    public static readonly (string Ticker, string Url)[] Issuers =
    [
        ("IBIT", "https://www.ishares.com/us/products/333011/ibit/latest-holdings.csv"),
    ];

    /// <summary>Returns whether the file changed, and how many funds failed. A failed fund keeps its stored rows.</summary>
    public async Task<(bool Changed, int Failures)> UpdateAsync(string path)
    {
        var table = new TableFile(path, Header, keyColumns: 2, columns: 4);
        table.Load();
        var failures = 0;
        foreach (var (ticker, url) in Issuers)
        {
            try
            {
                using var response = await http.GetAsync(url);
                response.EnsureSuccessStatusCode();
                var snapshot = IsharesHoldings.Parse(await response.Content.ReadAsStringAsync());
                table.Set(Row(snapshot.AsOf, ticker, snapshot.SharesOutstanding, snapshot.BitcoinHeld));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[etf holdings] {ticker} failed: {ex.Message}");
                failures++;
            }
        }

        var changed = await table.SaveAsync();
        Console.WriteLine($"[etf holdings] changed: {changed} -> {path}");
        return (changed, failures);
    }

    internal static string[] Row(DateOnly asOf, string ticker, decimal shares, decimal bitcoin) =>
    [
        TableFile.Cell(asOf),
        TableFile.Cell(ticker),
        TableFile.Cell(shares),
        TableFile.Cell(bitcoin),
    ];
}
