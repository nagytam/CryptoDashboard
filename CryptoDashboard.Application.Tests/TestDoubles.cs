using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Tests;

internal sealed class FakePriceHistory(params CoinHistory[] coins) : IPriceHistory
{
    public IReadOnlyList<CoinHistory> Coins => coins;

    public IReadOnlyList<CoinHistory> CoinsFrom(string sourceName) => coins;

    public DateTime? LastUpdatedUtc => null;
}

internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
