using System.Globalization;
using System.Text;
using System.Text.Json;
using CryptoDashboard.Application.Economy;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Risk;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Risk;

namespace CryptoDashboard.Application.Assistant;

/// <summary>The risk of one coin, or of every coin, over its daily history.</summary>
public sealed class GetRiskStatisticsTool(IPriceHistory prices, IRiskFreeRateHistory rates) : IAiTool
{
    public string Name => "get_risk_statistics";

    public string Description =>
        "Gets the risk of one coin, or of every coin when no symbol is given, from its daily history: total return, " +
        "annualised volatility, the largest fall from a peak (max drawdown) and the Sharpe ratio against the 1-year US " +
        "Treasury yield. Use it for questions about risk, volatility, drawdown or risk-adjusted return. " +
        "Pass days to use only the last N days.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("symbol", "string", "Coin symbol such as BTC or ETH. Leave out for every coin.", Required: false),
        new("days", "integer", "Use only the last this many days, such as 365. Leave out for all the history.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var symbol = FeedText.Text(arguments, "symbol");
        var days = ToolArguments.GetInt(arguments, "days");
        IReadOnlyList<CoinHistory> coins;
        if (symbol is null)
        {
            coins = prices.Coins;
        }
        else if (PriceTools.Find(prices, symbol) is { } coin)
        {
            coins = [coin];
        }
        else
        {
            return Task.FromResult(PriceTools.UnknownCoin(prices, symbol));
        }

        var riskFree = RiskAnalysis.RiskFreePercent(rates);
        var lines = coins.Select(coin => Describe(RiskMeasures.For(coin, days, riskFree)));
        var text = new StringBuilder(string.Join(Environment.NewLine, lines));
        text.Append(Environment.NewLine).Append(riskFree is { } rate
            ? $"Sharpe ratio uses a risk-free rate of {FeedText.Number(rate, "0.00")}% a year (1-year US Treasury)."
            : "No risk-free rate is available, so no Sharpe ratio is given.");
        return Task.FromResult(text.ToString());
    }

    private static string Describe(CoinRiskStatistics statistics)
    {
        var coin = statistics.Symbol.Replace("USDT", "");
        if (statistics.Days < RiskMeasures.MinCandles)
        {
            return $"{coin}: {statistics.Days} days of history; at least {RiskMeasures.MinCandles} are needed.";
        }

        return $"{coin} ({statistics.Days} days, {PriceTools.Date(statistics.From)} to {PriceTools.Date(statistics.To)}): " +
               $"total return {Signed(statistics.TotalReturnPercent)}, annualised volatility {Plain(statistics.AnnualisedVolatilityPercent)}%, " +
               $"max drawdown {Plain(statistics.MaxDrawdownPercent)}%, Sharpe ratio {Plain(statistics.SharpeRatio)}.";
    }

    private static string Plain(decimal? value) =>
        value is { } number ? number.ToString("0.00", CultureInfo.InvariantCulture) : "n/a";

    private static string Signed(decimal? value) =>
        value is { } number ? number.ToString("+0.00;-0.00", CultureInfo.InvariantCulture) + "%" : "n/a";
}

/// <summary>How closely the daily returns of two coins have moved together.</summary>
public sealed class GetReturnCorrelationTool(IPriceHistory prices) : IAiTool
{
    public string Name => "get_return_correlation";

    public string Description =>
        "Gets how closely the daily returns of two coins have moved together, as a correlation from -1 (opposite moves) " +
        "to 1 (the same moves), over the days both have. Use it for questions about how two coins move together or " +
        "whether they diversify each other. Pass days to use only the last N days.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("first", "string", "The first coin symbol, such as BTC."),
        new("second", "string", "The second coin symbol, such as ETH."),
        new("days", "integer", "Use only the last this many days, such as 90. Leave out for all the history.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var firstSymbol = FeedText.Text(arguments, "first");
        var secondSymbol = FeedText.Text(arguments, "second");
        var first = PriceTools.Find(prices, firstSymbol);
        if (first is null)
        {
            return Task.FromResult(PriceTools.UnknownCoin(prices, firstSymbol));
        }

        var second = PriceTools.Find(prices, secondSymbol);
        if (second is null)
        {
            return Task.FromResult(PriceTools.UnknownCoin(prices, secondSymbol));
        }

        var correlation = RiskAnalysis.ReturnCorrelation(first, second, ToolArguments.GetInt(arguments, "days"));
        if (correlation.Coefficient is not { } coefficient)
        {
            return Task.FromResult(
                $"Not enough shared daily returns between {first.CoinSymbol} and {second.CoinSymbol} to give a correlation " +
                $"({correlation.Observations} shared days).");
        }

        return Task.FromResult(
            $"The daily returns of {first.CoinSymbol} and {second.CoinSymbol} have a correlation of " +
            $"{coefficient.ToString("0.00", CultureInfo.InvariantCulture)} over {correlation.Observations} shared days.");
    }
}
