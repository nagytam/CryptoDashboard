using System.Globalization;

namespace CryptoUpdater.Market;

/// <summary>
/// A semicolon-separated table, gzip-compressed like the other data files: a header line, then one row per key.
/// The key is the first <see cref="keyColumns"/> cells, so a row is replaced or merged by its date (or date and symbol).
/// A file is written only when its content changes, so an unchanged run leaves the repository alone.
/// </summary>
internal sealed class TableFile(string path, string header, int keyColumns, int columns)
{
    private readonly SortedDictionary<string, string[]> _rows = new(StringComparer.Ordinal);

    /// <summary>Reads the stored rows, so that <see cref="Merge"/> can keep the cells a run does not have. Skipped for a file written in full.</summary>
    public void Load()
    {
        if (!File.Exists(path))
        {
            return;
        }

        foreach (var line in GzipFile.ReadLines(path).Skip(1))
        {
            var cells = line.Split(';');
            if (cells.Length == columns)
            {
                _rows[Key(cells)] = cells;
            }
        }
    }

    /// <summary>Replaces the row with the same key.</summary>
    public void Set(string[] cells)
    {
        CheckLength(cells);
        _rows[Key(cells)] = cells;
    }

    /// <summary>Adds the row, or fills in the cells the stored row does not have yet: an empty cell in <paramref name="cells"/> keeps the stored value.</summary>
    public void Merge(string[] cells)
    {
        CheckLength(cells);
        var key = Key(cells);
        if (!_rows.TryGetValue(key, out var stored))
        {
            _rows[key] = cells;
            return;
        }

        for (var i = 0; i < cells.Length; i++)
        {
            if (cells[i].Length > 0)
            {
                stored[i] = cells[i];
            }
        }
    }

    /// <summary>Removes the rows that match the predicate, so that a day's rows can be replaced in full.</summary>
    public void Remove(Func<string[], bool> match)
    {
        foreach (var key in _rows.Where(pair => match(pair.Value)).Select(pair => pair.Key).ToList())
        {
            _rows.Remove(key);
        }
    }

    /// <summary>True when a stored or added row matches the predicate.</summary>
    public bool Any(Func<string[], bool> match) => _rows.Values.Any(match);

    /// <summary>Writes the file if its content differs from the stored one. Returns true when it was written.</summary>
    public Task<bool> SaveAsync() =>
        WriteIfChangedAsync(path, header, _rows.Values.Select(cells => string.Join(';', cells)));

    /// <summary>Writes a header and rows to a gzip file, unless the stored file already has exactly these lines.</summary>
    public static async Task<bool> WriteIfChangedAsync(string path, string header, IEnumerable<string> rows)
    {
        var lines = new List<string> { header };
        lines.AddRange(rows);
        if (File.Exists(path) && GzipFile.ReadLines(path).SequenceEqual(lines))
        {
            return false;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await GzipFile.WriteLinesAsync(path, lines);
        return true;
    }

    /// <summary>A cell as it is written: no separator or line break, and never null.</summary>
    public static string Cell(string? value) => (value ?? string.Empty).Replace(';', ',').ReplaceLineEndings(" ").Trim();

    public static string Cell(decimal? value) => value is { } number ? number.ToString(CultureInfo.InvariantCulture) : string.Empty;

    public static string Cell(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private string Key(string[] cells) => string.Join('|', cells.Take(keyColumns));

    private void CheckLength(string[] cells)
    {
        if (cells.Length != columns)
        {
            throw new ArgumentException($"A row of {path} needs {columns} cells, got {cells.Length}.");
        }
    }
}
