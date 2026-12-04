using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.BitcoinNetwork;
using CryptoDashboard.Domain.Network;

namespace CryptoDashboard.Infrastructure.BitcoinNetwork;

/// <summary>
/// The Bitcoin network file embedded into this assembly at build time: <c>network/BitcoinNetwork.txt.gz</c>, written by
/// CryptoUpdater. An empty cell is a day the source had no figure for. Rows are "Date;HashRateThs;Difficulty;Transactions;FeesUsd;UniqueAddresses".
/// </summary>
public sealed class EmbeddedBitcoinNetwork : IBitcoinNetwork
{
    private const string ResourceName = "network/BitcoinNetwork.txt.gz";

    private readonly Lazy<IReadOnlyList<BitcoinNetworkDay>> _history;

    public EmbeddedBitcoinNetwork()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the network file.</param>
    public EmbeddedBitcoinNetwork(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<BitcoinNetworkDay>>(() => Load(resources));
    }

    public IReadOnlyList<BitcoinNetworkDay> History => _history.Value;

    private static IReadOnlyList<BitcoinNetworkDay> Load(Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream(ResourceName);
        if (stream is null)
        {
            return [];
        }

        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        var days = new List<BitcoinNetworkDay>();
        var header = true;
        while (reader.ReadLine() is { } line)
        {
            if (header)
            {
                header = false;
                continue;
            }

            var parts = line.Split(';');
            if (parts.Length != 6 || !DateOnly.TryParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                continue;
            }

            days.Add(new BitcoinNetworkDay(date, Number(parts[1]), Number(parts[2]), Number(parts[3]), Number(parts[4]), Number(parts[5])));
        }

        return days;
    }

    private static decimal? Number(string cell) =>
        decimal.TryParse(cell, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
}
