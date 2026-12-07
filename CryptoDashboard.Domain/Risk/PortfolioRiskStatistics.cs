namespace CryptoDashboard.Domain.Risk;

/// <summary>
/// The risk and return of the portfolio basket over a window of its daily returns. Percentages are in percent.
/// <see cref="MaxDrawdownPercent"/> is zero or negative. <see cref="SharpeRatio"/> is as for a coin.
/// <see cref="ValueAtRiskPercent"/> is the one-day loss, as a positive percentage, that the portfolio did not exceed on 95%
/// of the days in the window (historical simulation). Every value that needs too few days, or a risk-free rate, is null.
/// </summary>
public sealed record PortfolioRiskStatistics(
    DateOnly From,
    DateOnly To,
    int Days,
    decimal? TotalReturnPercent,
    decimal? AnnualisedVolatilityPercent,
    decimal? MaxDrawdownPercent,
    decimal? SharpeRatio,
    decimal? ValueAtRiskPercent);

public static class PortfolioRisk
{
    /// <summary>The share of days that the one-day loss may exceed, as a fraction: 5%, for a 95% confidence level.</summary>
    public const decimal TailShare = 0.05m;

    /// <summary>
    /// The statistics of the basket's daily returns (the value-weighted daily returns of the holdings), over
    /// its last <paramref name="windowDays"/> returns, or over all of them when that is null or not positive.
    /// <paramref name="riskFreePercent"/> is the annual risk-free rate in percent, or null when unknown.
    /// </summary>
    public static PortfolioRiskStatistics For(IReadOnlyList<(DateOnly Date, decimal Return)> returns, int? windowDays, decimal? riskFreePercent)
    {
        ArgumentNullException.ThrowIfNull(returns);

        var window = windowDays is { } days && days > 0 && returns.Count > days
            ? returns.Skip(returns.Count - days).ToList()
            : returns.ToList();
        if (window.Count == 0)
        {
            return new PortfolioRiskStatistics(default, default, 0, null, null, null, null, null);
        }

        var from = window[0].Date;
        var to = window[^1].Date;
        var daily = window.Select(point => point.Return).ToList();

        // The value of 1 at the start of the window, moved by each day's return: the basket as a price series.
        var index = new List<decimal>(daily.Count + 1) { 1m };
        foreach (var value in daily)
        {
            index.Add(index[^1] * (1m + value));
        }

        // The window of returns is counted as days, so one candle more than there are returns.
        var candles = daily.Count + 1;
        if (candles < RiskMeasures.MinCandles)
        {
            return new PortfolioRiskStatistics(from, to, window.Count, null, null, null, null, null);
        }

        var totalReturn = (index[^1] - 1m) * 100m;
        var volatility = RiskMeasures.AnnualisedVolatility(daily);
        var sharpe = volatility is { } vol && vol > 0 && riskFreePercent is { } riskFree
            ? (RiskMeasures.AnnualisedMeanReturn(daily) - riskFree) / vol
            : (decimal?)null;

        return new PortfolioRiskStatistics(
            from,
            to,
            window.Count,
            totalReturn,
            volatility,
            RiskMeasures.MaxDrawdown(index),
            sharpe,
            ValueAtRisk(daily));
    }

    /// <summary>
    /// The historical one-day value at risk: the loss at the tail share of the sorted daily returns, as a positive
    /// percentage. Zero when the tail holds no loss, that is when the worst 5% of days were not losses.
    /// </summary>
    internal static decimal ValueAtRisk(IReadOnlyList<decimal> daily)
    {
        var sorted = daily.Order().ToList();
        var rank = (int)Math.Ceiling(sorted.Count * TailShare) - 1;
        var worst = sorted[Math.Clamp(rank, 0, sorted.Count - 1)];
        return Math.Max(0m, -worst) * 100m;
    }
}
