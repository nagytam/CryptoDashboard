namespace CryptoDashboard.Domain.Derivatives;

/// <summary>
/// The position and volume ratios of one perpetual-futures market on Binance, on one day. The accounts ratio of
/// <see cref="DerivativesDay"/> counts all accounts; these two measure other groups of traders.
/// <see cref="TopTraderLongShortRatio"/> is the ratio of the positions of the largest accounts that are long to those that are short.
/// <see cref="TakerBuySellRatio"/> is the buy volume to the sell volume of the market orders taken on the day.
/// A value is null when the source had none for that day.
/// </summary>
public sealed record DerivativeRatioDay(DateOnly Date, string Symbol, decimal? TopTraderLongShortRatio, decimal? TakerBuySellRatio);

/// <summary>The ratios of the derivatives page that can be charted.</summary>
public enum LongShortKind
{
    AllAccounts,
    TopTraders,
    TakerVolume,
}
