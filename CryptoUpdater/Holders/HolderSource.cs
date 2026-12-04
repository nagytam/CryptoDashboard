namespace CryptoUpdater;

/// <summary>The account with the largest balance of a coin, as a source reports it.</summary>
internal sealed record TopHolder(string Address, decimal Balance, string? Label, bool IsContract);

/// <summary>One coin and the source its largest holder is read from.</summary>
internal interface IHolderSource
{
    /// <summary>The coin's ticker, e.g. "ETH". It is the key of the coin in the stored file.</summary>
    string Symbol { get; }

    /// <summary>The name of the source, as the app's settings name it, e.g. "Blockscout".</summary>
    string SourceName { get; }

    /// <summary>Returns the account with the largest balance. Throws when the source cannot be read or has no account.</summary>
    Task<TopHolder> FetchTopAsync();
}
