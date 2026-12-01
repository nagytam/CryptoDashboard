using System.IO.Compression;

namespace CryptoUpdater;

/// <summary>Reads and writes the gzip-compressed text files the updater maintains.</summary>
internal static class GzipFile
{
    /// <summary>Returns every line of the decompressed file.</summary>
    public static List<string> ReadLines(string path)
    {
        var lines = new List<string>();
        using var stored = File.OpenRead(path);
        using var gzip = new GZipStream(stored, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        while (reader.ReadLine() is { } line)
        {
            lines.Add(line);
        }

        return lines;
    }

    /// <summary>Writes the lines, compressed at the highest level (gzip level 9).</summary>
    public static async Task WriteLinesAsync(string path, IEnumerable<string> lines)
    {
        // SmallestSize is the highest compression level: gzip level 9.
        using var file = File.Create(path);
        using var gzip = new GZipStream(file, CompressionLevel.SmallestSize);
        using var writer = new StreamWriter(gzip);
        foreach (var line in lines)
        {
            await writer.WriteLineAsync(line);
        }
    }
}
