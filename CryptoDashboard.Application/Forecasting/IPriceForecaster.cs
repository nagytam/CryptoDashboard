using CryptoDashboard.Domain.Forecasting;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Forecasting;

/// <summary>Port: forecasts the daily close of a coin. The infrastructure layer chooses the model.</summary>
public interface IPriceForecaster
{
    /// <summary>
    /// Forecasts the next <paramref name="horizonDays"/> daily closes. Returns null when the history is too short
    /// to train on, or when the model cannot produce a finite forecast.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The horizon is outside <see cref="ForecastRules.HorizonRange"/>.</exception>
    PriceForecast? Forecast(CoinHistory coin, int horizonDays);
}

/// <summary>The rules every forecast must follow, shared by the page and the model adapters.</summary>
public static class ForecastRules
{
    /// <summary>The horizons the page offers, in days.</summary>
    public static readonly IReadOnlyList<int> HorizonChoices = [7, 30, 90];

    /// <summary>The horizon a forecast starts with, in days.</summary>
    public const int DefaultHorizonDays = 30;

    /// <summary>The shortest and longest horizon a forecast accepts, in days.</summary>
    public const int MinHorizonDays = 1;
    public const int MaxHorizonDays = 90;

    /// <summary>The fewest daily candles a coin needs before a forecast is made.</summary>
    public const int MinHistoryDays = 60;

    public static (int Min, int Max) HorizonRange => (MinHorizonDays, MaxHorizonDays);

    public static bool IsValidHorizon(int horizonDays) =>
        horizonDays >= MinHorizonDays && horizonDays <= MaxHorizonDays;
}
