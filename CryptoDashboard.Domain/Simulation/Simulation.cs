namespace CryptoDashboard.Domain.Simulation;

public enum TradeSide
{
    Buy,
    Sell,
}

/// <summary>One executed simulated trade. <c>Amount</c> is the traded value in USD before the fee.</summary>
public sealed record SimulatedTrade(DateOnly Date, TradeSide Side, decimal Price, decimal Quantity, decimal Amount, decimal PortfolioValue);

/// <summary>Portfolio value at a daily close.</summary>
public sealed record EquityPoint(DateOnly Date, decimal Value);

/// <summary>Outcome of one simulation run.</summary>
public sealed record SimulationResult(
    string StrategyName,
    decimal InitialInvestment,
    decimal FinalValue,
    decimal ReturnPercent,
    decimal MaxDrawdownPercent,
    IReadOnlyList<SimulatedTrade> Trades,
    IReadOnlyList<EquityPoint> Equity);
