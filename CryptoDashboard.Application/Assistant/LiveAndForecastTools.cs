using System.Globalization;
using System.Text.Json;
using CryptoDashboard.Application.Forecasting;
using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.Prices;

namespace CryptoDashboard.Application.Assistant;

/// <summary>The newest live tick of one coin, from the exchange streams the Live prices page keeps open.</summary>
public sealed class GetLivePriceTool(LivePriceService live, IPriceHistory prices) : IAiTool
{
    public string Name => "get_live_price";

    public string Description =>
        "Gets the newest live price of one coin from the exchange streams: last price, 24-hour change, high, low and volume. " +
        "Only coins the Live prices page is streaming have one. Use it for the price right now.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("symbol", "string", "Coin symbol such as BTC, ETH, SOL, XRP, ADA or DOGE."),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var symbol = FeedText.Text(arguments, "symbol");
        if (symbol is null)
        {
            return Task.FromResult(PriceTools.UnknownCoin(prices, symbol));
        }

        var coin = PriceTools.Find(prices, symbol);
        var key = coin?.Symbol ?? symbol.ToUpperInvariant();
        if (!live.Latest.TryGetValue(key, out var tick))
        {
            return Task.FromResult(
                $"There is no live price for '{symbol}'. Live prices exist only for coins the Live prices page is streaming, " +
                "and none has arrived for this one.");
        }

        var time = tick.EventTimeUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        return Task.FromResult(
            $"{coin?.Name ?? tick.Symbol} ({tick.Symbol}) from {tick.Source} at {time} UTC: last price {PriceTools.Usd(tick.Price)}, " +
            $"24-hour change {PriceTools.Percent(tick.ChangePercent24h)}, 24-hour high {PriceTools.Usd(tick.High24h)}, " +
            $"low {PriceTools.Usd(tick.Low24h)}, volume {PriceFormatting.Volume(tick.Volume24h)} coins.");
    }
}

/// <summary>A statistical forecast of the daily close of one coin, from its daily history.</summary>
public sealed class GetPriceForecastTool(IPriceForecaster forecaster, IPriceHistory prices) : IAiTool
{
    public string Name => "get_price_forecast";

    public string Description =>
        "Forecasts one coin's daily close for the next N days (1 to 90, default 30), with the expected close and a band. " +
        "It is a model estimate from past prices, not a sure prediction. Use it for questions about where a price is heading.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("symbol", "string", "Coin symbol such as BTC, ETH, SOL, XRP, ADA or DOGE."),
        new("horizon_days", "integer", "How many days ahead to forecast, from 1 to 90. Default 30.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var symbol = FeedText.Text(arguments, "symbol");
        var coin = PriceTools.Find(prices, symbol);
        if (coin is null)
        {
            return Task.FromResult(PriceTools.UnknownCoin(prices, symbol));
        }

        var horizon = ToolArguments.GetInt(arguments, "horizon_days") ?? ForecastRules.DefaultHorizonDays;
        if (!ForecastRules.IsValidHorizon(horizon))
        {
            return Task.FromResult(
                $"The 'horizon_days' argument must be a whole number from {ForecastRules.MinHorizonDays} to {ForecastRules.MaxHorizonDays}.");
        }

        if (coin.Candles.Count < ForecastRules.MinHistoryDays)
        {
            return Task.FromResult(
                $"There is not enough history to forecast {coin.Name}: it has {coin.Candles.Count} daily candles " +
                $"and needs at least {ForecastRules.MinHistoryDays}.");
        }

        var forecast = forecaster.Forecast(coin, horizon);
        if (forecast is null or { Points.Count: 0 })
        {
            return Task.FromResult($"The forecast model could not make a forecast for {coin.Name}.");
        }

        var last = forecast.Points[^1];
        return Task.FromResult(
            $"{coin.Name} ({coin.CoinSymbol}), forecast from the daily closes up to {PriceTools.Date(forecast.LastObservedDate)} " +
            $"(last close {PriceTools.Usd(forecast.LastClose)}). Expected close on {PriceTools.Date(last.Date)}, {horizon} days ahead: " +
            $"{PriceTools.Usd(last.Expected)}, with the model's band from {PriceTools.Usd(last.LowerBound)} " +
            $"to {PriceTools.Usd(last.UpperBound)}. This is a statistical estimate, not financial advice.");
    }
}
