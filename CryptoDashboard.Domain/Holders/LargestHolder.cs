namespace CryptoDashboard.Domain.Holders;

/// <summary>
/// The account that holds the largest balance of one coin, as its data source reported it on the day of <see cref="AsOf"/>.
/// <see cref="Symbol"/> is the coin's ticker (for example "ETH"), <see cref="Source"/> the name of the source (the key of
/// <see cref="LargestHolderSources"/>). <see cref="Balance"/> is in whole coins. <see cref="Label"/> is the name the source
/// gives the account, or null. <see cref="IsContract"/> is true when the account is a smart contract, not a wallet.
/// </summary>
public sealed record LargestHolder(
    string Symbol,
    string Source,
    string Address,
    decimal Balance,
    string? Label,
    bool IsContract,
    DateOnly AsOf);
