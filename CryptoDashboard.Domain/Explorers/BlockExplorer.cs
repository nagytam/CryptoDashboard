namespace CryptoDashboard.Domain.Explorers;

/// <summary>
/// A public block explorer of one coin's chain. Each format takes the address, transaction or block with {0}.
/// <see cref="Coin"/> is the coin's ticker, e.g. "BTC".
/// </summary>
public sealed record BlockExplorer(
    string Coin,
    string Name,
    string Url,
    string AddressUrlFormat,
    string TransactionUrlFormat,
    string BlockUrlFormat);

/// <summary>The block explorers the app links to, one per coin.</summary>
public static class BlockExplorers
{
    public static readonly BlockExplorer Bitcoin = new(
        "BTC", "mempool.space", "https://mempool.space/",
        "https://mempool.space/address/{0}", "https://mempool.space/tx/{0}", "https://mempool.space/block/{0}");

    public static readonly BlockExplorer Ethereum = new(
        "ETH", "Blockscout", "https://eth.blockscout.com/",
        "https://eth.blockscout.com/address/{0}", "https://eth.blockscout.com/tx/{0}", "https://eth.blockscout.com/block/{0}");

    /// <summary>XRPScan shows the XRP ledgers by their index, which is the block of the XRP chain.</summary>
    public static readonly BlockExplorer Ripple = new(
        "XRP", "XRPScan", "https://xrpscan.com/",
        "https://xrpscan.com/account/{0}", "https://xrpscan.com/tx/{0}", "https://xrpscan.com/ledger/{0}");

    public static readonly IReadOnlyList<BlockExplorer> All = [Bitcoin, Ethereum, Ripple];

    /// <summary>The explorer of a coin, matched by its ticker without case. Null when no explorer is known for it.</summary>
    public static BlockExplorer? ForCoin(string coin) =>
        All.FirstOrDefault(explorer => string.Equals(explorer.Coin, coin, StringComparison.OrdinalIgnoreCase));

    public static string AddressUrl(BlockExplorer explorer, string address) => Format(explorer.AddressUrlFormat, address);

    public static string TransactionUrl(BlockExplorer explorer, string transaction) => Format(explorer.TransactionUrlFormat, transaction);

    public static string BlockUrl(BlockExplorer explorer, string block) => Format(explorer.BlockUrlFormat, block);

    private static string Format(string format, string value) =>
        string.Format(System.Globalization.CultureInfo.InvariantCulture, format, value);
}
