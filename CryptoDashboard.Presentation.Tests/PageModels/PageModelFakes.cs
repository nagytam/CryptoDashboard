using CryptoDashboard.Application.Economy;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Stocks;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Stocks;
using Microsoft.JSInterop;

namespace CryptoDashboard.Presentation.Tests.PageModels;

/// <summary>
/// An in-memory browser for the page models: localStorage, the confirmation dialog and the file download. Set
/// <see cref="Answer"/> to choose what the confirmation says, and <see cref="RefuseWrites"/> to make storage fail.
/// </summary>
internal sealed class FakeBrowser : IJSRuntime
{
    public Dictionary<string, string> Storage { get; } = [];

    /// <summary>The answer to every confirmation dialog.</summary>
    public bool Answer { get; set; } = true;

    /// <summary>When true, every localStorage write fails, as in a browser with storage turned off.</summary>
    public bool RefuseWrites { get; set; }

    /// <summary>The messages of the confirmation dialogs that were shown.</summary>
    public List<string> Confirmations { get; } = [];

#pragma warning disable BL0016 // The fake answers in memory; no real JS interop call is made, so try/catch guarding does not apply.
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => Respond<TValue>(identifier, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
        Respond<TValue>(identifier, args);
#pragma warning restore BL0016

    private ValueTask<TValue> Respond<TValue>(string identifier, object?[]? args)
    {
        switch (identifier)
        {
            case "localStorage.getItem":
                return ValueTask.FromResult((TValue)(object?)(Storage.TryGetValue((string)args![0]!, out var value) ? value : null)!);
            case "localStorage.setItem":
                if (RefuseWrites)
                {
                    throw new JSException("The storage is full.");
                }

                Storage[(string)args![0]!] = (string)args[1]!;
                return ValueTask.FromResult((TValue)(object?)null!);
            case "confirm":
                Confirmations.Add((string)args![0]!);
                return ValueTask.FromResult((TValue)(object)Answer);
            case "import":
                return ValueTask.FromResult((TValue)(object)new NoOpModule());
            default:
                throw new InvalidOperationException($"Unexpected JavaScript call: {identifier}");
        }
    }
}

/// <summary>A JavaScript module that accepts every call and does nothing, such as the theme module.</summary>
internal sealed class NoOpModule : IJSObjectReference
{
#pragma warning disable BL0016 // The module answers in memory; no real JS interop call is made.
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => ValueTask.FromResult<TValue>(default!);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
        ValueTask.FromResult<TValue>(default!);
#pragma warning restore BL0016

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

/// <summary>A price history that holds the given coins for every source.</summary>
internal sealed class FakePriceHistory(params CoinHistory[] coins) : IPriceHistory
{
    public IReadOnlyList<CoinHistory> Coins => coins;

    public IReadOnlyList<CoinHistory> CoinsFrom(string sourceName) => coins;

    public DateTime? LastUpdatedUtc => null;
}

internal sealed class FakeStockMarket : IStockMarket
{
    public IReadOnlyList<Stock> Stocks { get; } = [];
}

internal sealed class FakeExchangeRates : IExchangeRateHistory
{
    public IReadOnlyList<ExchangeRateHistory> Series { get; } = [];
}

internal sealed class FakeRiskFreeRates : IRiskFreeRateHistory
{
    public IReadOnlyList<RiskFreeRateHistory> Benchmarks { get; } = [];
}

internal static class Candles
{
    /// <summary>A daily history that ends on the given day, with a close that rises a little each day.</summary>
    public static IReadOnlyList<CoinPrice> Daily(DateOnly last, int days)
    {
        var first = last.AddDays(-(days - 1));
        return Enumerable.Range(0, days)
            .Select(i =>
            {
                var close = 100m + i;
                return new CoinPrice(first.AddDays(i), close, close, close, close, 1m);
            })
            .ToList();
    }
}
