using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Banks;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.PensionFunds;
using CryptoDashboard.Domain.Pillar3a;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Regulation;

namespace CryptoDashboard.Application.Settings;

/// <summary>
/// The user's settings. The presentation layer stores them in the browser; this type only defines their shape,
/// their defaults and how a stored or edited value is cleaned up.
/// </summary>
/// <param name="Coins">The coin symbols shown on the pages.</param>
/// <param name="DailySource">The active daily data source, by name: where the daily candles come from.</param>
/// <param name="RealtimeSource">The active realtime data source, by name: the exchange that streams live prices.</param>
/// <param name="MoneySupplySource">The active money supply data source, by name: where the money supply series comes from.</param>
/// <param name="NationalDebtSource">The active national debt data source, by name: where the national debt series comes from.</param>
/// <param name="InflationSource">The active inflation data source, by name: where the consumer price index series comes from.</param>
/// <param name="RegulationSource">The active crypto regulation data source, by name: where the per-country crypto rules come from.</param>
/// <param name="RiskFreeRateSource">The active risk-free rate data source, by name: where the US Treasury yields come from.</param>
/// <param name="Pillar3aSource">The active Säule 3a data source, by name: where the account rates of the providers come from.</param>
/// <param name="BankCryptoPolicySource">The active bank crypto policy data source, by name: where the top banks and their crypto policy come from.</param>
/// <param name="PensionFundRateSource">The active pension fund rate data source, by name: where the BVG minimum rates and the pension fund averages come from.</param>
public sealed record AppSettings(
    IReadOnlyList<string> Coins,
    string DailySource,
    string RealtimeSource,
    string MoneySupplySource,
    string NationalDebtSource,
    string InflationSource,
    string RegulationSource,
    string RiskFreeRateSource,
    string Pillar3aSource,
    string BankCryptoPolicySource,
    string PensionFundRateSource)
{
    /// <summary>
    /// The settings a browser starts with: BTC, ETH and SOL, from Yahoo Finance (daily), Binance (realtime), FRED
    /// (money supply, national debt and inflation), the US Treasury (risk-free rates) and the crypto regulation survey.
    /// </summary>
    public static AppSettings Defaults { get; } = new(
        DisplayedCoins.DefaultSymbols,
        PriceSources.YahooFinance.Name,
        RealtimeSources.Binance.Name,
        MoneySupplySources.Fred.Name,
        NationalDebtSources.Fred.Name,
        InflationSources.Fred.Name,
        RegulationSources.Survey.Name,
        RiskFreeRateSources.UsTreasury.Name,
        Pillar3aSources.VermogensZentrum.Name,
        BankCryptoPolicySources.TopBanks.Name,
        PensionFundRateSources.SwissPensionFunds.Name);

    /// <summary>
    /// Returns a valid copy of the given settings. Coin symbols are trimmed, upper-cased, without duplicates or blanks.
    /// Each data source must be a known source of its own kind, otherwise that kind falls back to its default.
    /// An empty coin selection falls back to the default coins, because a page without coins has nothing to show.
    /// </summary>
    public static AppSettings Normalize(
        IEnumerable<string>? coins,
        string? dailySource,
        string? realtimeSource,
        string? moneySupplySource,
        string? nationalDebtSource,
        string? inflationSource,
        string? regulationSource = null,
        string? riskFreeRateSource = null,
        string? pillar3aSource = null,
        string? bankCryptoPolicySource = null,
        string? pensionFundRateSource = null)
    {
        var cleanCoins = (coins ?? [])
            .Where(symbol => !string.IsNullOrWhiteSpace(symbol))
            .Select(symbol => symbol.Trim().ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return new AppSettings(
            cleanCoins.Count == 0 ? Defaults.Coins : cleanCoins,
            IsKnown(dailySource, DataSourceKind.Daily) ? dailySource! : Defaults.DailySource,
            IsKnown(realtimeSource, DataSourceKind.Realtime) ? realtimeSource! : Defaults.RealtimeSource,
            IsKnown(moneySupplySource, DataSourceKind.MoneySupply) ? moneySupplySource! : Defaults.MoneySupplySource,
            IsKnown(nationalDebtSource, DataSourceKind.NationalDebt) ? nationalDebtSource! : Defaults.NationalDebtSource,
            IsKnown(inflationSource, DataSourceKind.Inflation) ? inflationSource! : Defaults.InflationSource,
            IsKnown(regulationSource, DataSourceKind.Regulation) ? regulationSource! : Defaults.RegulationSource,
            IsKnown(riskFreeRateSource, DataSourceKind.RiskFreeRate) ? riskFreeRateSource! : Defaults.RiskFreeRateSource,
            IsKnown(pillar3aSource, DataSourceKind.Pillar3a) ? pillar3aSource! : Defaults.Pillar3aSource,
            IsKnown(bankCryptoPolicySource, DataSourceKind.BankCryptoPolicy) ? bankCryptoPolicySource! : Defaults.BankCryptoPolicySource,
            IsKnown(pensionFundRateSource, DataSourceKind.PensionFundRates) ? pensionFundRateSource! : Defaults.PensionFundRateSource);
    }

    private static bool IsKnown(string? name, DataSourceKind kind) =>
        name is not null && DataSources.Of(kind).Any(source => string.Equals(source.Name, name, StringComparison.Ordinal));
}
