namespace CryptoDashboard.Domain.Cryptography;

/// <summary>The family an algorithm belongs to. The order is the filter order on the overview.</summary>
public enum CryptoCategory
{
    /// <summary>Encrypts data with one shared key.</summary>
    SymmetricEncryption,

    /// <summary>Turns data into a fixed-size digest.</summary>
    Hash,

    /// <summary>Turns a password into a key or hash slowly, so guessing is expensive.</summary>
    PasswordHashing,

    /// <summary>Public-key signatures and key agreement with today's mathematics.</summary>
    Asymmetric,

    /// <summary>Public-key algorithms designed to resist quantum computers.</summary>
    PostQuantum,
}

/// <summary>
/// The security status of an algorithm today. <see cref="Safe"/> has no known practical attack, <see cref="Deprecated"/>
/// is withdrawn or disallowed by a standards body but not practically broken, and <see cref="Broken"/> has a practical
/// attack or was broken in the analysis.
/// </summary>
public enum CryptoStatus
{
    Safe,
    Deprecated,
    Broken,
}

/// <summary>
/// How a quantum computer changes an algorithm's security. <see cref="Safe"/> keeps at least 128 bits of security
/// against the best known quantum attack, <see cref="Weakened"/> loses about half its strength so it needs a larger
/// size, and <see cref="Vulnerable"/> is broken outright by a known quantum algorithm (Shor's algorithm).
/// </summary>
public enum QuantumSafety
{
    Safe,
    Weakened,
    Vulnerable,
}

/// <summary>
/// One algorithm of the overview. <see cref="StatusSince"/> is the year the algorithm was broken or deprecated, and is
/// null when <see cref="Status"/> is <see cref="CryptoStatus.Safe"/>. <see cref="ReplacementSlug"/> names the algorithm
/// to use instead, for the algorithms that are no longer safe. The texts are short English descriptions.
/// </summary>
public sealed record CryptoAlgorithm
{
    /// <summary>The name in the address of the algorithm's page, for example <c>aes-256-gcm</c>.</summary>
    public required string Slug { get; init; }

    public required string Name { get; init; }

    public required CryptoCategory Category { get; init; }

    /// <summary>The year the algorithm was introduced: published as a standard, or proposed in its first paper.</summary>
    public required int IntroducedYear { get; init; }

    public required CryptoStatus Status { get; init; }

    /// <summary>The year the algorithm was declared broken or deprecated, or null when it is still safe.</summary>
    public int? StatusSince { get; init; }

    /// <summary>Why the status is what it is, in one or two sentences.</summary>
    public required string StatusNote { get; init; }

    public required QuantumSafety Quantum { get; init; }

    /// <summary>What the quantum rating means for this algorithm.</summary>
    public required string QuantumNote { get; init; }

    /// <summary>One sentence for the overview table.</summary>
    public required string Summary { get; init; }

    /// <summary>A short description for the algorithm's own page.</summary>
    public required string Details { get; init; }

    /// <summary>The standard or specification the algorithm is defined in, for example <c>NIST FIPS 197</c>.</summary>
    public required string Standard { get; init; }

    /// <summary>A link to the standard or the main analysis, or null when no stable page is listed.</summary>
    public string? ReferenceUrl { get; init; }

    /// <summary>The slug of the algorithm to use instead, or null when the algorithm is safe.</summary>
    public string? ReplacementSlug { get; init; }
}
