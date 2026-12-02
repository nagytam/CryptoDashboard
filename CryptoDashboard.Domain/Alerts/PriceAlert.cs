namespace CryptoDashboard.Domain.Alerts;

public enum AlertDirection
{
    /// <summary>Fires when the price is at or above the level.</summary>
    Above,

    /// <summary>Fires when the price is at or below the level.</summary>
    Below,
}

/// <summary>How the threshold of an alert is measured.</summary>
public enum AlertUnit
{
    /// <summary>The threshold is the price level in USD.</summary>
    Usd,

    /// <summary>The threshold is a percentage away from <see cref="PriceAlert.ReferencePrice"/>.</summary>
    Percent,
}

/// <summary>
/// A price level the user wants to hear about. It fires once, when a live price first meets the level, and stays
/// fired (<see cref="TriggeredAtUtc"/> set) until the user re-arms it.
/// <para>
/// For a <see cref="AlertUnit.Usd"/> alert the <see cref="Threshold"/> is the level. For a
/// <see cref="AlertUnit.Percent"/> alert the <see cref="Threshold"/> is the percentage change, measured from
/// <see cref="ReferencePrice"/>, the price when the alert was set: an <see cref="AlertDirection.Above"/> alert
/// fires at the reference raised by the percentage, a <see cref="AlertDirection.Below"/> alert at the reference
/// lowered by it.
/// </para>
/// </summary>
public sealed record PriceAlert(
    Guid Id,
    string Symbol,
    AlertDirection Direction,
    decimal Threshold,
    DateTime? TriggeredAtUtc = null,
    decimal? TriggeredPrice = null,
    AlertUnit Unit = AlertUnit.Usd,
    decimal? ReferencePrice = null);

/// <summary>The result of checking alerts against one price: the alerts after the check, and the ones that just fired.</summary>
public sealed record AlertCheck(IReadOnlyList<PriceAlert> Alerts, IReadOnlyList<PriceAlert> Fired);

/// <summary>The rules shared by price and portfolio alerts: when an alert is valid and the level it fires at.</summary>
public static class AlertLevel
{
    /// <summary>
    /// Whether an alert with these settings can be stored and checked: the threshold is positive. A percentage alert
    /// also needs its reference value, and a falling one must stay below 100%, so its level is still above zero.
    /// </summary>
    public static bool IsValid(AlertDirection direction, AlertUnit unit, decimal threshold, decimal? reference) =>
        threshold > 0 && unit switch
        {
            AlertUnit.Usd => true,
            AlertUnit.Percent => reference > 0 && (direction == AlertDirection.Above || threshold < 100),
            _ => false,
        };

    /// <summary>The level an alert fires at, in USD; null when the settings are not valid.</summary>
    public static decimal? Of(AlertDirection direction, AlertUnit unit, decimal threshold, decimal? reference)
    {
        if (!IsValid(direction, unit, threshold, reference))
        {
            return null;
        }

        if (unit == AlertUnit.Usd)
        {
            return threshold;
        }

        var change = threshold / 100m;
        return direction == AlertDirection.Above
            ? reference!.Value * (1m + change)
            : reference!.Value * (1m - change);
    }

    public static bool IsMet(AlertDirection direction, decimal level, decimal value) =>
        direction == AlertDirection.Above ? value >= level : value <= level;
}

public static class PriceAlerts
{
    /// <summary>Whether the alert needs a symbol as well as valid settings.</summary>
    public static bool IsValid(PriceAlert alert) =>
        !string.IsNullOrWhiteSpace(alert.Symbol)
        && AlertLevel.IsValid(alert.Direction, alert.Unit, alert.Threshold, alert.ReferencePrice);

    /// <summary>The price level the alert fires at, in USD; null when the alert is not valid.</summary>
    public static decimal? Level(PriceAlert alert) =>
        string.IsNullOrWhiteSpace(alert.Symbol) ? null : AlertLevel.Of(alert.Direction, alert.Unit, alert.Threshold, alert.ReferencePrice);

    public static bool IsMet(PriceAlert alert, decimal price) =>
        Level(alert) is { } level && AlertLevel.IsMet(alert.Direction, level, price);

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
