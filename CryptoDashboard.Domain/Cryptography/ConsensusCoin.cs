namespace CryptoDashboard.Domain.Cryptography;

/// <summary>How the nodes of a network agree on the next block.</summary>
public enum ConsensusMechanism
{
    /// <summary>Miners compete to solve a hash puzzle; the chain with the most work wins.</summary>
    ProofOfWork,

    /// <summary>Validators lock up (stake) coins as collateral and are chosen in proportion to their stake.</summary>
    ProofOfStake,
}

/// <summary>
/// A cryptocurrency and the consensus mechanism it runs. <see cref="Variant"/> names the concrete protocol or
/// algorithm, for example Scrypt for Litecoin or Ouroboros for Cardano.
/// </summary>
public sealed record ConsensusCoin
{
    public required string Name { get; init; }

    /// <summary>The ticker symbol, for example <c>BTC</c>.</summary>
    public required string Ticker { get; init; }

    public required ConsensusMechanism Mechanism { get; init; }

    /// <summary>The concrete protocol or algorithm of the mechanism, for example <c>SHA-256</c> or <c>Gasper</c>.</summary>
    public required string Variant { get; init; }
}
