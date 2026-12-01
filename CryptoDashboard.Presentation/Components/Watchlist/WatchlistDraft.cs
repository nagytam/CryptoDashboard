using CryptoDashboard.Domain.Alerts;

namespace CryptoDashboard.Components;

/// <summary>
/// The values typed into the watchlist and price alert forms. The page owns one instance, and the cards bind the fields
/// directly, so the page sees each change when it saves.
/// </summary>
public sealed class WatchlistDraft
{
    /// <summary>The coin chosen to add to the watchlist.</summary>
    public string WatchSymbol { get; set; } = "";

    /// <summary>The coin chosen for a new price alert.</summary>
    public string AlertSymbol { get; set; } = "";

    public AlertDirection AlertDirection { get; set; } = AlertDirection.Above;

    /// <summary>The level in USD for a new price alert.</summary>
    public decimal? AlertLevel { get; set; }
}
