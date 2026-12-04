using System.Globalization;
using CryptoDashboard.Domain.Holders;

namespace CryptoUpdater;

/// <summary>
/// The largest holder file, LargestHolders.txt.gz: a header line, then one coin per line. The app reads its columns by
/// name. Balances are in whole coins; a missing label is empty; the flags are true or false.
/// </summary>
internal static class LargestHolderFile
{
    public const string FileName = "LargestHolders.txt.gz";

    public const string Header = "Symbol;Source;Address;Balance;Label;Contract;AsOf";

    /// <summary>Reads the stored rows. A missing file has none.</summary>
    public static List<LargestHolder> Read(string path)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        var lines = GzipFile.ReadLines(path);
        var columns = lines.Count > 0 ? lines[0].Split(';') : [];
        int Column(string name) => Array.IndexOf(columns, name);
        var symbol = Column("Symbol");
        var source = Column("Source");
        var address = Column("Address");
        var balance = Column("Balance");
        var label = Column("Label");
        var contract = Column("Contract");
        var asOf = Column("AsOf");
        if (new[] { symbol, source, address, balance, label, contract, asOf }.Any(index => index < 0))
        {
            return [];
        }

        var rows = new List<LargestHolder>();
        foreach (var line in lines.Skip(1).Where(line => line.Length > 0))
        {
            var values = line.Split(';');
            if (values.Length < columns.Length)
            {
                continue;
            }

            if (decimal.TryParse(values[balance], NumberStyles.Float, CultureInfo.InvariantCulture, out var amount)
                && DateOnly.TryParseExact(values[asOf], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                rows.Add(new LargestHolder(
                    values[symbol],
                    values[source],
                    values[address],
                    amount,
                    string.IsNullOrEmpty(values[label]) ? null : values[label],
                    values[contract] == "true",
                    date));
            }
        }

        return rows;
    }

    /// <summary>The header and one line per row. Separators and line breaks in a label are replaced by spaces.</summary>
    public static List<string> Lines(IEnumerable<LargestHolder> rows)
    {
        var lines = new List<string> { Header };
        foreach (var row in rows)
        {
            var label = (row.Label ?? "").Replace(';', ' ').ReplaceLineEndings(" ");
            lines.Add(string.Join(';',
                row.Symbol,
                row.Source,
                row.Address,
                row.Balance.ToString(CultureInfo.InvariantCulture),
                label,
                row.IsContract ? "true" : "false",
                row.AsOf.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        }

        return lines;
    }
}
