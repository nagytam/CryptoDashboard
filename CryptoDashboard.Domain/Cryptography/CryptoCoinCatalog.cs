using static CryptoDashboard.Domain.Cryptography.CryptoCoinRole;

namespace CryptoDashboard.Domain.Cryptography;

/// <summary>
/// The cryptocurrencies of the overview and the catalog algorithms they rely on. Where a coin uses a variant that has
/// no entry of its own (secp256k1, Keccak-256), it names the closest entry of the same family.
/// </summary>
public static class CryptoCoinCatalog
{
    public static readonly IReadOnlyList<CryptoCoin> All =
    [
        new()
        {
            Name = "Bitcoin",
            Ticker = "BTC",
            Uses = [new("sha-256", Hashing), new("ecdsa-p256", Signatures)],
        },
        new()
        {
            Name = "Bitcoin Cash",
            Ticker = "BCH",
            Uses = [new("sha-256", Hashing), new("ecdsa-p256", Signatures)],
        },
        new()
        {
            Name = "Ethereum",
            Ticker = "ETH",
            Uses = [new("sha3-256", Hashing), new("ecdsa-p256", Signatures)],
        },
        new()
        {
            Name = "Tron",
            Ticker = "TRX",
            Uses = [new("sha3-256", Hashing), new("ecdsa-p256", Signatures)],
        },
        new()
        {
            Name = "Ripple",
            Ticker = "XRP",
            Uses = [new("ecdsa-p256", Signatures), new("ed25519", Signatures)],
        },
        new()
        {
            Name = "Solana",
            Ticker = "SOL",
            Uses = [new("sha-256", Hashing), new("ed25519", Signatures)],
        },
        new()
        {
            Name = "Cardano",
            Ticker = "ADA",
            Uses = [new("ed25519", Signatures)],
        },
        new()
        {
            Name = "Monero",
            Ticker = "XMR",
            Uses = [new("sha3-256", Hashing), new("ed25519", Signatures)],
        },
    ];

    /// <summary>The coins that rely on the algorithm with the slug, in catalog order, with the role of each.</summary>
    public static IReadOnlyList<(CryptoCoin Coin, CryptoCoinRole Role)> UsersOf(string algorithmSlug) =>
        All.SelectMany(coin => coin.Uses
                .Where(use => string.Equals(use.AlgorithmSlug, algorithmSlug, StringComparison.Ordinal))
                .Select(use => (coin, use.Role)))
            .ToList();
}
