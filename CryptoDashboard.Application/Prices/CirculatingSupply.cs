namespace CryptoDashboard.Application.Prices;

/// <summary>
/// Circulating supply per coin, in coins, keyed by the trading-pair symbol. Market capitalization is the latest
/// close times this number.
/// </summary>
/// <remarks>
/// These are approximate, hand-maintained figures, not live data. Update them when the supply changes
/// materially. A coin without an entry is left off the market capitalization page.
/// </remarks>
public static class CirculatingSupply
{
    public static readonly IReadOnlyDictionary<string, decimal> Default = new Dictionary<string, decimal>
    {
        ["BTCUSDT"] = 20_000_000m,
        ["ETHUSDT"] = 120_700_000m,
        ["SOLUSDT"] = 570_000_000m,
        ["XRPUSDT"] = 60_000_000_000m,
        ["ADAUSDT"] = 37_000_000_000m,
        ["DOGEUSDT"] = 151_000_000_000m,
    };
}
