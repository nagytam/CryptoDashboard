using System.Reflection;
using CryptoDashboard.DataFeeds;

namespace CryptoDashboard.Infrastructure.Common;

/// <summary>
/// The datafeed database of the app. CryptoUpdater archives the datafeed files as <c>DataFeeds.zip</c>, which is embedded
/// into this assembly. The archive is restored into an in-memory database the first time a datafeed is read, and every
/// datafeed is read from that database. Null when the archive is not embedded, so no datafeed is found.
/// </summary>
internal static class DataFeedStore
{
    private static readonly Lazy<DataFeedDatabase?> Database = new(Restore);

    /// <summary>A reader over the lines of a datafeed file, e.g. <c>supply/CoinSupply.txt.gz</c>, or null when there is no such file.</summary>
    public static TextReader? OpenText(string name)
    {
        var content = Database.Value?.Content(name);
        return content is null ? null : new StringReader(content);
    }

    private static DataFeedDatabase? Restore()
    {
        using var archive = typeof(DataFeedStore).Assembly.GetManifestResourceStream(DataFeedArchive.FileName);
        return archive is null ? null : DataFeedArchive.Open(archive);
    }
}
