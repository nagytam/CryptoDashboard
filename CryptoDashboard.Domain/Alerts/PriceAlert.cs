namespace CryptoDashboard.Domain.Alerts;

public enum AlertDirection
{
    /// <summary>Fires when the price is at or above the threshold.</summary>
    Above,

    /// <summary>Fires when the price is at or below the threshold.</summary>
    Below,
}

/// <summary>
/// A price level the user wants to hear about. It fires once, when a live price first meets the level, and stays
/// fired (<see cref="TriggeredAtUtc"/> set) until the user re-arms it.
/// </summary>
public sealed record PriceAlert(
    Guid Id,
    string Symbol,
    AlertDirection Direction,
    decimal Threshold,
    DateTime? TriggeredAtUtc = null,
    decimal? TriggeredPrice = null);

/// <summary>The result of checking alerts against one price: the alerts after the check, and the ones that just fired.</summary>
public sealed record AlertCheck(IReadOnlyList<PriceAlert> Alerts, IReadOnlyList<PriceAlert> Fired);

public static class PriceAlerts
{
    public static bool IsValid(string symbol, decimal threshold) =>
        !string.IsNullOrWhiteSpace(symbol) && threshold > 0;

    public static bool IsMet(PriceAlert alert, decimal price) =>
        alert.Direction == AlertDirection.Above ? price >= alert.Threshold : price <= alert.Threshold;

    /// <summary>
    /// Checks the alerts of one symbol against a new price. Armed alerts that the price meets are marked as fired at
    /// <paramref name="nowUtc"/>. Other alerts are returned unchanged.
    /// </summary>
    public static AlertCheck Check(IReadOnlyList<PriceAlert> alerts, string symbol, decimal price, DateTime nowUtc)
    {
        var fired = new List<PriceAlert>();
        var result = new List<PriceAlert>(alerts.Count);
        foreach (var alert in alerts)
        {
            if (alert.TriggeredAtUtc is null
                && string.Equals(alert.Symbol, symbol, StringComparison.Ordinal)
                && IsMet(alert, price))
            {
                var triggered = alert with { TriggeredAtUtc = nowUtc, TriggeredPrice = price };
                fired.Add(triggered);
                result.Add(triggered);
            }
            else
            {
                result.Add(alert);
            }
        }

        return new AlertCheck(result, fired);
    }
}
