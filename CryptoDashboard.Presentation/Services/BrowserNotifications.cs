using Microsoft.JSInterop;

namespace CryptoDashboard.Services;

/// <summary>
/// Shows the alerts as browser notifications, through <c>js/notifications.js</c>. The permission is the browser's, and
/// it is granted by the visitor on a page button. Every call returns a safe value when the browser has no notifications
/// or the script cannot be loaded, so an alert is still shown on the page in that case.
/// </summary>
public sealed class BrowserNotifications(IJSRuntime js) : IAsyncDisposable
{
    public const string Granted = "granted";
    public const string Denied = "denied";
    public const string Default = "default";
    public const string Unsupported = "unsupported";

    private IJSObjectReference? _module;

    /// <summary>The permission the browser holds for this site: granted, denied, default (not asked yet) or unsupported.</summary>
    public async Task<string> PermissionAsync() => await CallAsync<string>("permission") ?? Unsupported;

    /// <summary>Asks the browser for permission. Must be called from a click on the page.</summary>
    public async Task<string> RequestPermissionAsync() => await CallAsync<string>("requestPermission") ?? Unsupported;

    /// <summary>Shows a notice. Returns false when the permission is not granted or the browser refuses.</summary>
    public async Task<bool> ShowAsync(string title, string body) => await CallAsync<bool>("show", title, body);

    private async Task<T?> CallAsync<T>(string function, params object?[] arguments)
    {
        try
        {
            _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/notifications.js");
            return await _module.InvokeAsync<T>(function, arguments);
        }
        catch (JSException)
        {
            return default;
        }
        catch (JSDisconnectedException)
        {
            return default;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The browser is gone, and the module with it.
        }
    }
}
