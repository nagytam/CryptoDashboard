using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Risk;

namespace CryptoDashboard.Application.Risk;

/// <summary>The inputs the risk statistics need from the rest of the app, kept free of UI code.</summary>
public static class RiskAnalysis
{
    /// <summary>The risk-free rate in percent a year: the latest yield of the 1-year US Treasury. Null when there is none.</summary>
    public static decimal? RiskFreePercent(IRiskFreeRateHistory rates) =>
        rates.Benchmarks.FirstOrDefault(benchmark => benchmark.Years == 1)?.Latest?.Yield;

    /// <summary>
    /// How closely the daily returns of two coins moved together over the last <paramref name="windowDays"/> days of
    /// each (all days when null). The correlation is over the dates both coins have a return for.
    /// </summary>
    public static Correlation ReturnCorrelation(CoinHistory first, CoinHistory second, int? windowDays)
    {
        var firstReturns = RiskMeasures.DailyReturns(RiskMeasures.Window(first.Candles, windowDays));
        var secondReturns = RiskMeasures.DailyReturns(RiskMeasures.Window(second.Candles, windowDays));
        return CorrelationStatistics.Between(firstReturns, secondReturns.ToDictionary(point => point.Date, point => point.Return));
    }
}
