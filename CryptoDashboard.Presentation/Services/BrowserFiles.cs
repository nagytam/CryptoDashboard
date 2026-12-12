using Microsoft.JSInterop;
using static CryptoDashboard.Localization.Loc;

namespace CryptoDashboard.Services;

/// <summary>
/// The two browser features the pages use outside the markup: the confirmation dialog and the file download. Both
/// are wrapped here so that the page models can be tested without a browser, and so that the fallbacks are the same
/// everywhere. A browser that cannot show the dialog answers no, so nothing is changed without consent.
/// </summary>
public sealed class BrowserFiles(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? _download;

    /// <summary>True when the visitor confirms. Without a dialog the answer is no.</summary>
    public async Task<bool> ConfirmAsync(string message)
    {
        try
        {
            return await js.InvokeAsync<bool>("confirm", message);
        }
        catch (JSException)
        {
            return false;
        }
    }

    /// <summary>Saves the bytes as a file. Returns null on success, or the message to show when the browser refused.</summary>
    public async Task<string?> SaveFileAsync(string fileName, string contentType, byte[] bytes)
    {
        try
        {
            _download ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/download.js");
            await _download.InvokeVoidAsync("saveFile", fileName, contentType, Convert.ToBase64String(bytes));
            return null;
        }
        catch (JSException ex)
        {
            return F("The file could not be downloaded: {0}", ex.Message);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_download is not null)
        {
            await _download.DisposeAsync();
        }
    }
}
