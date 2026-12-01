namespace CryptoDashboard.Domain.Forecasting;

/// <summary>
/// How a forecast method did on past days, when each forecast was made only from the days before it.
/// </summary>
/// <param name="HorizonDays">The forecast horizon that was tested.</param>
/// <param name="Forecasts">How many forecasts were made, one per origin day.</param>
/// <param name="FirstTarget">The first day whose close was forecast.</param>
/// <param name="LastTarget">The last day whose close was forecast.</param>
/// <param name="ModelErrorPercent">Mean absolute error of the model's expected close, as a percent of the actual close.</param>
/// <param name="NoChangeErrorPercent">The same error for the simplest baseline: the close stays at the origin's close.</param>
/// <param name="InsideBandPercent">How often the actual close lay inside the model's band. A calibrated 95% band gives about 95.</param>
public sealed record ForecastBacktest(
    int HorizonDays,
    int Forecasts,
    DateOnly FirstTarget,
    DateOnly LastTarget,
    decimal ModelErrorPercent,
    decimal NoChangeErrorPercent,
    decimal InsideBandPercent);
