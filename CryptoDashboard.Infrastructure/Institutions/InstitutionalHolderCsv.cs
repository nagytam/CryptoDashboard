using System.Globalization;
using CryptoDashboard.Domain.Institutions;

namespace CryptoDashboard.Infrastructure.Institutions;

/// <summary>
/// Reads InstitutionalHolders.txt: a header line, then one holding per line. Columns are read by name. Blank lines and
/// lines starting with # are skipped. The file is maintained by hand from the sources named in each row.
/// </summary>
public static class InstitutionalHolderCsv
{
    public static List<InstitutionalHolder> ReadRows(TextReader reader)
    {
        string? headerLine;
        do
        {
            headerLine = reader.ReadLine();
        }
        while (headerLine is not null && (headerLine.Length == 0 || headerLine.StartsWith('#')));

        var header = headerLine?.Split(';') ?? throw new FormatException("The institutional holder file has no header.");
        int Column(string name) => Array.IndexOf(header, name) is var index and >= 0
            ? index
            : throw new FormatException($"The institutional holder file has no {name} column.");

        var name = Column("Name");
        var type = Column("Type");
        var coin = Column("Coin");
        var amount = Column("Amount");
        var asOf = Column("AsOf");
        var source = Column("Source");

        var rows = new List<InstitutionalHolder>();
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var values = line.Split(';');
            if (values.Length < header.Length)
            {
                throw new FormatException($"An institutional holder row has {values.Length} values, expected {header.Length}: {line}");
            }

            rows.Add(new InstitutionalHolder(
                values[name],
                values[type],
                values[coin],
                decimal.Parse(values[amount], NumberStyles.Float, CultureInfo.InvariantCulture),
                DateOnly.ParseExact(values[asOf], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                values[source]));
        }

        return rows;
    }
}
