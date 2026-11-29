using CryptoDashboard.Application.Settings;

namespace CryptoDashboard.Application.Prices;

/// <summary>
/// The daily source the user chose in Settings, by name. The assistant reads prices through
/// <see cref="SelectedDailyPriceHistory"/>, which follows this value, and the presentation layer sets it before each question.
/// </summary>
public sealed class ActiveDailySource
{
    public string Name { get; set; } = AppSettings.Defaults.DailySource;
}
