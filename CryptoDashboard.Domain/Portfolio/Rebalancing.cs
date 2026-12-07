namespace CryptoDashboard.Domain.Portfolio;

/// <summary>
/// The share of the portfolio a holding should be, in percent. A holding with no target is left alone by a rebalance.
/// </summary>
public sealed record PortfolioTarget(Guid HoldingId, decimal Percent);

/// <summary>
/// One targeted holding: its value now, its share of the targeted value now and the share it should have, in percent, and
/// the trade that closes the gap. A positive <see cref="TradeValue"/> is a purchase, a negative one a sale, both in US
/// dollars. <see cref="TradeUnits"/> is the same trade in units of the holding, or null when it has no price.
/// </summary>
public sealed record RebalanceLine(
    Holding Holding,
    decimal CurrentValue,
    decimal CurrentPercent,
    decimal TargetPercent,
    decimal TradeValue,
    decimal? TradeUnits);

/// <summary>
/// The rebalance of the targeted holdings among themselves. <see cref="TargetTotalPercent"/> is the sum of their targets; the
/// plan is <see cref="IsBalanced"/> only when that is exactly 100 and at least one holding is targeted. The trades are
/// worked out against the value of the targeted holdings, <see cref="TargetedValue"/>.
/// </summary>
public sealed record RebalancePlan(
    IReadOnlyList<RebalanceLine> Lines,
    decimal TargetedValue,
    decimal TargetTotalPercent)
{
    public bool IsBalanced => Lines.Count > 0 && TargetTotalPercent == 100m;
}

public static class Rebalancing
{
    /// <summary>
    /// The plan for the holdings in <paramref name="lines"/> that are priced, have a value, and have a target in
    /// <paramref name="targets"/>. A holding with no price, or with no target, is left out of the plan and of the total.
    /// </summary>
    public static RebalancePlan Plan(IReadOnlyList<HoldingLine> lines, IReadOnlyList<PortfolioTarget> targets)
    {
        var target = targets
            .GroupBy(item => item.HoldingId)
            .ToDictionary(group => group.Key, group => group.First().Percent);

        var targeted = lines
            .Where(line => line.Status == HoldingStatus.Priced
                && line.Value is > 0m
                && target.ContainsKey(line.Holding.Id))
            .ToList();

        var targetedValue = targeted.Sum(line => line.Value!.Value);
        var targetTotal = targeted.Sum(line => target[line.Holding.Id]);

        var rows = targeted.Select(line =>
        {
            var percent = target[line.Holding.Id];
            var value = line.Value!.Value;
            var wanted = targetedValue * percent / 100m;
            var trade = wanted - value;
            var units = line.Price is { Price: > 0m } price ? trade / price.Price : (decimal?)null;
            return new RebalanceLine(line.Holding, value, value / targetedValue * 100m, percent, trade, units);
        }).ToList();

        return new RebalancePlan(rows, targetedValue, targetTotal);
    }
}
