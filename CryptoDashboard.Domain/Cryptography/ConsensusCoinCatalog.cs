using static CryptoDashboard.Domain.Cryptography.ConsensusMechanism;

namespace CryptoDashboard.Domain.Cryptography;

/// <summary>
/// The cryptocurrencies of the consensus page, each with the mechanism it runs. Tron is listed as proof of stake
/// although it is delegated: its token holders vote for a small set of block producers, which is a variant of the
/// same stake-based family.
/// </summary>
public static class ConsensusCoinCatalog
{
    public static readonly IReadOnlyList<ConsensusCoin> All =
    [
        new()
        {
            Name = "Bitcoin",
            Ticker = "BTC",
            Mechanism = ProofOfWork,
            Variant = "SHA-256",
        },
        new()
        {
            Name = "Bitcoin Cash",
            Ticker = "BCH",
            Mechanism = ProofOfWork,
            Variant = "SHA-256",
        },
        new()
        {
            Name = "Litecoin",
            Ticker = "LTC",
            Mechanism = ProofOfWork,
            Variant = "Scrypt",
        },
        new()
        {
            Name = "Dogecoin",
            Ticker = "DOGE",
            Mechanism = ProofOfWork,
            Variant = "Scrypt, merge-mined with Litecoin",
        },
        new()
        {
            Name = "Monero",
            Ticker = "XMR",
            Mechanism = ProofOfWork,
            Variant = "RandomX",
        },
        new()
        {
            Name = "Ethereum",
            Ticker = "ETH",
            Mechanism = ProofOfStake,
            Variant = "Gasper",
        },
        new()
        {
            Name = "Cardano",
            Ticker = "ADA",
            Mechanism = ProofOfStake,
            Variant = "Ouroboros Praos",
        },
        new()
        {
            Name = "Solana",
            Ticker = "SOL",
            Mechanism = ProofOfStake,
            Variant = "Stake-weighted voting (Tower BFT) with Proof of History",
        },
        new()
        {
            Name = "Polkadot",
            Ticker = "DOT",
            Mechanism = ProofOfStake,
            Variant = "Nominated PoS with GRANDPA and BABE",
        },
        new()
        {
            Name = "Tron",
            Ticker = "TRX",
            Mechanism = ProofOfStake,
            Variant = "Delegated PoS",
        },
    ];

    /// <summary>The coins that run the mechanism, in catalog order.</summary>
    public static IReadOnlyList<ConsensusCoin> Running(ConsensusMechanism mechanism) =>
        All.Where(coin => coin.Mechanism == mechanism).ToList();
}
