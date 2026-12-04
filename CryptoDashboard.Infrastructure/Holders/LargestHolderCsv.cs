using System.Globalization;
using CryptoDashboard.Domain.Holders;

namespace CryptoDashboard.Infrastructure.Holders;

/// <summary>
/// Reads LargestHolders.txt.gz, once decompressed: a header line, then one coin per line. The columns are read by name,
/// so columns can be added to the end of the header later. A blank line is skipped.
/// </summary>
public static class LargestHolderCsv
{
    public static List<LargestHolder> ReadRows(TextReader reader)
    {
        var header = reader.ReadLine()?.Split(';') ?? throw new FormatException("The largest holder file has no header.");
        int Column(string name) => Array.IndexOf(header, name) is var index and >= 0
            ? index
            : throw new FormatException($"The largest holder file has no {name} column.");

        var symbol = Column("Symbol");
        var source = Column("Source");
        var address = Column("Address");
        var balance = Column("Balance");
        var label = Column("Label");
        var contract = Column("Contract");
        var asOf = Column("AsOf");

        var rows = new List<LargestHolder>();
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (line.Length == 0)
            {
                continue;
            }

            var values = line.Split(';');
            if (values.Length < header.Length)
            {
                throw new FormatException($"A largest holder row has {values.Length} values, expected {header.Length}: {line}");
            }

            rows.Add(new LargestHolder(
                values[symbol],
                values[source],
                values[address],
                decimal.Parse(values[balance], NumberStyles.Float, CultureInfo.InvariantCulture),
                string.IsNullOrEmpty(values[label]) ? null : values[label],
                bool.Parse(values[contract]),
                DateOnly.ParseExact(values[asOf], "yyyy-MM-dd", CultureInfo.InvariantCulture)));
        }

        return rows;
    }
}
