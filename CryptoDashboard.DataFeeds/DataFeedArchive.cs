using System.IO.Compression;

namespace CryptoDashboard.DataFeeds;

/// <summary>
/// The zip archive of the datafeed database. The updater writes it: the datafeed files are imported into an in-memory
/// database, the database is backed up to XML, and the XML is zipped. The web app embeds the archive and restores the database from it.
/// </summary>
public static class DataFeedArchive
{
    /// <summary>The file name of the archive, in the data directory.</summary>
    public const string FileName = "DataFeeds.zip";

    /// <summary>The name of the backup entry inside the archive.</summary>
    public const string EntryName = "DataFeeds.xml";

    // A fixed time keeps the archive byte-identical when the data is unchanged, so git sees a change only when the data changes.
    private static readonly DateTimeOffset FixedEntryTime = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Imports the datafeed files of the directory into a new in-memory database, backs it up and writes the backup to a zip
    /// archive at the path. The archive is replaced atomically. When the archive already holds the same files, it is left
    /// as it is: the backup records the time it was made, so rewriting it would change the file although the data did not.
    /// Returns whether the archive was written.
    /// </summary>
    public static bool Write(string dataDirectory, string archivePath)
    {
        using var database = DataFeedDatabase.Create();
        database.ImportDirectory(dataDirectory);

        if (File.Exists(archivePath))
        {
            using var stored = File.OpenRead(archivePath);
            using var existing = Open(stored);
            if (existing.HasSameFilesAs(database))
            {
                return false;
            }
        }

        using var backup = new MemoryStream();
        database.Backup(backup);
        backup.Position = 0;

        var temporaryPath = archivePath + ".tmp";
        using (var file = File.Create(temporaryPath))
        using (var archive = new ZipArchive(file, ZipArchiveMode.Create))
        {
            var entry = archive.CreateEntry(EntryName, CompressionLevel.SmallestSize);
            entry.LastWriteTime = FixedEntryTime;
            using var entryStream = entry.Open();
            backup.CopyTo(entryStream);
        }

        File.Move(temporaryPath, archivePath, overwrite: true);
        return true;
    }

    /// <summary>Restores the datafeed database from an archive written by <see cref="Write"/>.</summary>
    public static DataFeedDatabase Open(Stream archive)
    {
        using var zip = new ZipArchive(archive, ZipArchiveMode.Read, leaveOpen: true);
        var entry = zip.GetEntry(EntryName)
            ?? throw new InvalidDataException($"The archive has no {EntryName} entry.");

        using var entryStream = entry.Open();
        using var backup = new MemoryStream();
        entryStream.CopyTo(backup);
        backup.Position = 0;
        return DataFeedDatabase.Restore(backup);
    }
}
