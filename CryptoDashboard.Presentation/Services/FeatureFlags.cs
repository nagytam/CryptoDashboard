namespace CryptoDashboard.Services;

/// <summary>
/// Switches for pages that are finished but not released yet. A switch that is off hides its page from the menu,
/// and a direct visit to the page goes to the not-found page. Change the default here to release the page.
/// </summary>
public sealed class FeatureFlags
{
    /// <summary>The credit card page, which is the Payment costs page (/payment-costs). Off until it is released.</summary>
    public bool CreditCardPage { get; init; } = false;
}
