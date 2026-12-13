using System.Globalization;
using System.Text;

namespace CryptoUpdater.Market;

/// <summary>
/// Reads the "latest holdings" CSV of an iShares bitcoin fund: the day the holdings are as of, the shares outstanding and
/// the bitcoin the fund holds. The file starts with labelled lines (<c>Fund Holdings as of,"Dec 08, 2026"</c>,
/// <c>Shares Outstanding,"1,249,560,000.00"</c>), then a table whose <c>BTC</c> row has the bitcoin quantity.
/// </summary>
internal static class IsharesHoldings
{
    private const int QuantityColumn = 7;

    public readonly record struct Snapshot(DateOnly AsOf, decimal SharesOutstanding, decimal BitcoinHeld);

    /// <summary>Parses the file. Throws a <see cref="FormatException"/> when a value is missing, so a changed layout is not stored as zeros.</summary>
    public static Snapshot Parse(string csv)
    {
        DateOnly? asOf = null;
        decimal? shares = null;
        decimal? bitcoin = null;
        foreach (var line in csv.TrimStart('﻿').Split('\n'))
        {
            var cells = SplitLine(line.TrimEnd('\r'));
            if (cells.Count < 2)
            {
                continue;
            }

            switch (cells[0])
            {
                case "Fund Holdings as of":
                    asOf = DateOnly.TryParseExact(cells[1], "MMM dd, yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
                    break;
                case "Shares Outstanding":
                    shares = Number(cells[1]);
                    break;
                case "BTC" when cells.Count > QuantityColumn:
                    bitcoin = Number(cells[QuantityColumn]);
                    break;
            }
        }

        if (asOf is null || shares is null || bitcoin is null)
        {
            throw new FormatException("The iShares holdings file has no as-of date, shares outstanding or bitcoin row.");
        }

        return new Snapshot(asOf.Value, shares.Value, bitcoin.Value);
    }

    private static decimal? Number(string cell) =>
        decimal.TryParse(cell, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : null;

    /// <summary>Splits one CSV line, honouring double quotes (a quote inside quotes is written twice).</summary>
    internal static List<string> SplitLine(string line)
    {
        var cells = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        var i = 0;
        while (i < line.Length)
        {
            var c = line[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                {
                    cell.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    quoted = false;
                }
                else
                {
                    cell.Append(c);
                }
            }
            else if (c == '"')
            {
                quoted = true;
            }
            else if (c == ',')
            {
                cells.Add(cell.ToString());
                cell.Clear();
            }
            else
            {
                cell.Append(c);
            }

            i++;
        }

        cells.Add(cell.ToString());
        return cells;
    }
}
