using System.IO.Compression;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;

namespace CryptoDashboard.DataFeeds;

/// <summary>
/// The datafeed files in an in-memory relational database: one row per file, with the file's name (its path under the data
/// directory, separated by '/', e.g. <c>binance/BTCUSDT.txt.gz</c>) and its content, decompressed. The database is backed up to
/// XML and restored from it, so the same data can be shipped inside the app.
/// </summary>
public sealed class DataFeedDatabase : IDisposable
{
    // The SQL has no interpolated table name: EF Core turns every interpolated value into a parameter, so the statements
    // use placeholders only for the values and write the table name in the text.
    private const string CreateTableSql =
        "CREATE TABLE \"DataFeedFiles\" (\"Name\" text NOT NULL PRIMARY KEY, \"Content\" text NOT NULL)";
    private const string InsertSql = "INSERT INTO \"DataFeedFiles\" (\"Name\", \"Content\") VALUES ({0}, {1})";
    private const string SelectSql = "SELECT \"Content\" AS \"Value\" FROM \"DataFeedFiles\" WHERE \"Name\" = {0}";
    private const string NamesSql = "SELECT \"Name\" AS \"Value\" FROM \"DataFeedFiles\" ORDER BY \"Name\"";

    private readonly DbContext _context;

    private DataFeedDatabase(DbContext context)
    {
        _context = context;
    }

    /// <summary>Creates an empty database with the datafeed table.</summary>
    public static DataFeedDatabase Create()
    {
        var database = new DataFeedDatabase(NewContext());
        database._context.Database.ExecuteSqlRaw(CreateTableSql);
        return database;
    }

    /// <summary>Restores a database from a backup written by <see cref="Backup"/>.</summary>
    public static DataFeedDatabase Restore(Stream backup)
    {
        var database = new DataFeedDatabase(NewContext());
        database._context.Database.RestoreFromXml(backup);
        return database;
    }

    /// <summary>Imports every <c>.txt.gz</c> and <c>.txt</c> file under the directory. A <c>.gz</c> file is stored decompressed.</summary>
    public void ImportDirectory(string directory)
    {
        var files = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".txt.gz", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.Ordinal);

        foreach (var path in files)
        {
            var name = Path.GetRelativePath(directory, path).Replace(Path.DirectorySeparatorChar, '/');
            Add(name, ReadContent(path));
        }
    }

    /// <summary>The content of a file, or null when the database holds no file of that name.</summary>
    public string? Content(string name) =>
        _context.Database
            .SqlQuery<string>(FormattableStringFactory.Create(SelectSql, name))
            .FirstOrDefault();

    /// <summary>The names of the files, in name order.</summary>
    public IReadOnlyList<string> Names() =>
        _context.Database
            .SqlQuery<string>(FormattableStringFactory.Create(NamesSql))
            .ToList();

    /// <summary>Whether both databases hold the same files, with the same names and content.</summary>
    public bool HasSameFilesAs(DataFeedDatabase other)
    {
        var names = Names();
        if (!names.SequenceEqual(other.Names(), StringComparer.Ordinal))
        {
            return false;
        }

        return names.All(name => Content(name) == other.Content(name));
    }

    /// <summary>Writes the database to a stream as XML.</summary>
    public void Backup(Stream destination) => _context.Database.BackupToXml(destination);

    public void Dispose() => _context.Dispose();

    private void Add(string name, string content) =>
        _context.Database.ExecuteSql(FormattableStringFactory.Create(InsertSql, name, content));

    private static DbContext NewContext() =>
        new(new DbContextOptionsBuilder().UseRelationalInMemory().Options);

    private static string ReadContent(string path)
    {
        if (!path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
        {
            return File.ReadAllText(path);
        }

        using var stored = File.OpenRead(path);
        using var gzip = new GZipStream(stored, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        return reader.ReadToEnd();
    }
}
