namespace CryptoDashboard.Models;

public enum TradeSide
{
    Buy,
    Sell,
}

/// <summary>One executed simulated trade. <c>Amount</c> is the traded value in USD before the fee.</summary>
public sealed record SimulatedTrade(DateOnly Date, TradeSide Side, decimal Price, decimal Quantity, decimal Amount, decimal PortfolioValue);

/// <summary>Portfolio value at a daily close, in the shape the chart binds to.</summary>
public sealed record EquityPoint(DateTime Date, double Value);

/// <summary>Outcome of one simulation run.</summary>
public sealed record SimulationResult(
    string StrategyName,
    decimal InitialInvestment,
    decimal FinalValue,
    decimal ReturnPercent,
    decimal MaxDrawdownPercent,
    IReadOnlyList<SimulatedTrade> Trades,
    IReadOnlyList<EquityPoint> Equity);
