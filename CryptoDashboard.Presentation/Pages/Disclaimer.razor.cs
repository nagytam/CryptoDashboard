using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Components;
using CryptoDashboard.Services;

namespace CryptoDashboard.Pages;

public partial class Disclaimer
{
    private PriceSource? _historySource;

    protected override async Task OnInitializedAsync()
    {
        var settings = await UserSettings.LoadAsync();
        _historySource = DataSourceSelection.HistorySources(settings).FirstOrDefault();
    }
}
