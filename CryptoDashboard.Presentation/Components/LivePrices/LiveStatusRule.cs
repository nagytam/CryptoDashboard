using CryptoDashboard.Application.Prices;
using static CryptoDashboard.Localization.Loc;

namespace CryptoDashboard.Components;

/// <summary>
/// The status pill of the live page: what the feed is doing, in words, and a kind that picks its colour. Kept out of
/// the page so the rule can be tested without rendering it.
/// </summary>
public static class LiveStatusRule
{
    /// <param name="state">The state of the live feed.</param>
    /// <param name="subscribed">True when a coin is selected and at least one realtime source is chosen.</param>
    /// <param name="hasTick">True when a tick of the selected coin has arrived.</param>
    /// <param name="ageSeconds">The age of the last tick, in seconds.</param>
    /// <param name="staleAfterSeconds">The age after which a live feed counts as stale.</param>
    public static (string Kind, string Text) Describe(
        LiveFeedState state, bool subscribed, bool hasTick, long ageSeconds, long staleAfterSeconds)
    {
        // The lowercase state words are shared with the source list. The pill sets them in capitals.
        if (state == LiveFeedState.Failed)
        {
            return ("failed", T("connection failed"));
        }

        if (state == LiveFeedState.Reconnecting)
        {
            return ("connecting", T("Reconnecting"));
        }

        if (state == LiveFeedState.Connecting)
        {
            return ("connecting", T("Connecting"));
        }

        if (!subscribed || state == LiveFeedState.Stopped)
        {
            return ("idle", T("Not streaming"));
        }

        if (!hasTick)
        {
            return ("connecting", T("Waiting for ticks"));
        }

        return ageSeconds > staleAfterSeconds ? ("stale", T("Stale")) : ("live", T("live"));
    }
}
