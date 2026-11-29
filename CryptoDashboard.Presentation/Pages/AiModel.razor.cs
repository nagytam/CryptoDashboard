using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using CryptoDashboard.Application.AiModels;
using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Services;

namespace CryptoDashboard.Pages;

public partial class AiModel
{
    private AiModelStatus? _status;
    private AiModelTest? _test;
    private bool _testing;
    private bool _downloading;
    private double _progress;
    private string? _downloadError;

    private int ChecklistDone => _status?.Steps.Count(step => step.Completed) ?? 0;

    private ActivationStep? NextStep => _status?.Steps.FirstOrDefault(step => !step.Completed);

    protected override async Task OnInitializedAsync() => await RefreshAsync();

    private async Task RefreshAsync()
    {
        _test = null;
        _status = await Model.GetStatusAsync();
    }

    private async Task DownloadAsync()
    {
        _downloading = true;
        _downloadError = null;
        _progress = 0;

        try
        {
            await Model.DownloadAsync(async fraction =>
            {
                _progress = fraction;
                await InvokeAsync(StateHasChanged);
            });
        }
        catch (Exception exception)
        {
            _downloadError = $"The download did not complete: {exception.Message}";
        }
        finally
        {
            _downloading = false;
            await RefreshAsync();
        }
    }

    private async Task TestAsync()
    {
        _testing = true;
        try
        {
            _test = await Model.TestAsync();
        }
        finally
        {
            _testing = false;
        }
    }

    private string BadgeText() => _status!.Availability switch
    {
        AiModelAvailability.Available => "Ready",
        AiModelAvailability.Downloadable => "Download needed",
        AiModelAvailability.Downloading => "Downloading",
        _ => "Not available",
    };

    private string BadgeClass() => _status!.Availability switch
    {
        AiModelAvailability.Available => "text-bg-success",
        AiModelAvailability.Downloadable or AiModelAvailability.Downloading => "text-bg-info",
        _ => "text-bg-warning",
    };
}
