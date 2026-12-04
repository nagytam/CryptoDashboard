namespace CryptoDashboard.Domain.Holders;

/// <summary>
/// Where the largest holder data comes from. The name is the key the settings and the stored file use.
/// <see cref="AddressUrlFormat"/> is the page of the source that shows one account, with {0} for the address.
/// </summary>
public sealed record LargestHolderSource(string Name, string Url, string AddressUrlFormat);

/// <summary>The largest holder sources the application knows about.</summary>
public static class LargestHolderSources
{
    /// <summary>CryptoUpdater reads the largest XRP account from XRPScan's balance list, and the app links to its account page.</summary>
    public static readonly LargestHolderSource XrpScan = new("XRPScan", "https://xrpscan.com/", "https://xrpscan.com/account/{0}");

    /// <summary>CryptoUpdater reads the largest Ethereum account from the Blockscout explorer's address list.</summary>
    public static readonly LargestHolderSource Blockscout = new("Blockscout", "https://eth.blockscout.com/", "https://eth.blockscout.com/address/{0}");

    public static readonly IReadOnlyList<LargestHolderSource> All = [XrpScan, Blockscout];

    /// <summary>The address page of the named source, or null when the source is not known.</summary>
    public static string? AddressUrl(string sourceName, string address) =>
        All.FirstOrDefault(source => string.Equals(source.Name, sourceName, StringComparison.Ordinal)) is { } source
            ? string.Format(System.Globalization.CultureInfo.InvariantCulture, source.AddressUrlFormat, address)
            : null;
}
