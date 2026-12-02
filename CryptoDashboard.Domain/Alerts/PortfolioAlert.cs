namespace CryptoDashboard.Domain.Alerts;

/// <summary>
/// A level for the total value of the user's portfolio. Like a <see cref="PriceAlert"/> it fires once, when the value
/// first meets the level. For a percentage alert, <see cref="ReferenceValue"/> is the portfolio value when the alert
/// was set, and the threshold is measured from it.
/// </summary>
public sealed record PortfolioAlert(
    Guid Id,
    AlertDirection Direction,
    decimal Threshold,
    AlertUnit Unit = AlertUnit.Usd,
    decimal? ReferenceValue = null,
    DateTime? TriggeredAtUtc = null,
    decimal? TriggeredValue = null);

/// <summary>The result of checking portfolio alerts against one value: the alerts after the check, and the ones that just fired.</summary>
public sealed record PortfolioAlertCheck(IReadOnlyList<PortfolioAlert> Alerts, IReadOnlyList<PortfolioAlert> Fired);

public static class PortfolioAlerts
{
    public static bool IsValid(PortfolioAlert alert) =>
        AlertLevel.IsValid(alert.Direction, alert.Unit, alert.Threshold, alert.ReferenceValue);

    /// <summary>The portfolio value the alert fires at, in USD; null when the alert is not valid.</summary>
    public static decimal? Level(PortfolioAlert alert) =>
        AlertLevel.Of(alert.Direction, alert.Unit, alert.Threshold, alert.ReferenceValue);

    public static bool IsMet(PortfolioAlert alert, decimal value) =>
        Level(alert) is { } level && AlertLevel.IsMet(alert.Direction, level, value);

    /// <summary>Checks the armed alerts against the current portfolio value and marks the ones it meets as fired.</summary>
    public static PortfolioAlertCheck Check(IReadOnlyList<PortfolioAlert> alerts, decimal value, DateTime nowUtc)
    {
        var fired = new List<PortfolioAlert>();
        var result = new List<PortfolioAlert>(alerts.Count);
        foreach (var alert in alerts)
        {
            if (alert.TriggeredAtUtc is null && IsMet(alert, value))
            {
                var triggered = alert with { TriggeredAtUtc = nowUtc, TriggeredValue = value };
                fired.Add(triggered);
                result.Add(triggered);
            }
            else
            {
                result.Add(alert);
            }
        }

        return new PortfolioAlertCheck(result, fired);
    }
}
