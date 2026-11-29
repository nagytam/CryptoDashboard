namespace CryptoDashboard.Domain.Prices;

/// <summary>
/// One realtime update of a trading pair: the last price and the 24-hour rolling statistics the exchange
/// reports with it. Unlike <see cref="CoinPrice"/> this is not a daily candle. <see cref="Source"/> names the
/// <see cref="RealtimeSources"/> entry that sent it, and <see cref="Symbol"/> is always the application's symbol.
/// </summary>
public sealed record LiveTick(
    string Symbol,
    decimal Price,
    decimal ChangePercent24h,
    decimal High24h,
    decimal Low24h,
    decimal Volume24h,
    decimal QuoteVolume24h,
    DateTime EventTimeUtc,
    string Source);
