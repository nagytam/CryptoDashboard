namespace CryptoDashboard.Domain.Cryptography;

/// <summary>What a coin uses an algorithm for.</summary>
public enum CryptoCoinRole
{
    /// <summary>Signs transactions and proves ownership of an address.</summary>
    Signatures,

    /// <summary>Hashes blocks, transactions, addresses or the proof-of-work input.</summary>
    Hashing,
}

/// <summary>One algorithm of the catalog that a coin relies on, and for what.</summary>
public sealed record CryptoCoinUse(string AlgorithmSlug, CryptoCoinRole Role);

/// <summary>
/// A cryptocurrency and the main algorithms of the catalog it relies on. A coin lists only its main primitives, not
/// every detail of its protocol.
/// </summary>
public sealed record CryptoCoin
{
    public required string Name { get; init; }

    /// <summary>The ticker symbol, for example <c>BTC</c>.</summary>
    public required string Ticker { get; init; }

    public required IReadOnlyList<CryptoCoinUse> Uses { get; init; }
}
