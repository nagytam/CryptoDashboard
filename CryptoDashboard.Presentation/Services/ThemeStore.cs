using Microsoft.JSInterop;

namespace CryptoDashboard.Services;

/// <summary>The looks the visitor can choose from. The default is the light look the app has always had.</summary>
public enum AppTheme
{
    Default,
    Dark,
    Terminal,
}

/// <summary>The code each theme is stored and written under.</summary>
public static class Themes
{
    /// <summary>The stored code of a theme, such as "dark". The page's data-theme attribute takes the same code.</summary>
    public static string CodeOf(AppTheme theme) => theme switch
    {
        AppTheme.Dark => "dark",
        AppTheme.Terminal => "terminal",
        _ => "default",
    };

    /// <summary>The theme of a stored code, or the default when the code is missing or unknown.</summary>
    public static AppTheme FromCode(string? code) => code?.Trim().ToLowerInvariant() switch
    {
        "dark" => AppTheme.Dark,
        "terminal" => AppTheme.Terminal,
        _ => AppTheme.Default,
    };
}

/// <summary>
/// Keeps the theme the visitor chose in this browser's localStorage. Nothing is sent to the server.
/// The host page applies the stored theme before the app starts, so the first paint already has it.
/// </summary>
public sealed class ThemeStore(IJSRuntime js)
{
    private const string StorageKey = "cryptodashboard.theme";

    /// <summary>The stored theme, or the default when none is stored or storage is unavailable.</summary>
    public async Task<AppTheme> LoadAsync()
    {
        try
        {
            return Themes.FromCode(await js.InvokeAsync<string?>("localStorage.getItem", StorageKey));
        }
        catch (JSException)
        {
            // Browser storage is blocked (for example in private modes): the app still shows the default theme.
            return AppTheme.Default;
        }
    }

    /// <summary>Stores the theme in this browser and applies it to the page. Returns false when the browser refuses to store it.</summary>
    public async Task<bool> SaveAsync(AppTheme theme)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, Themes.CodeOf(theme));
        }
        catch (JSException)
        {
            return false;
        }

        await ApplyAsync(theme);
        return true;
    }

    /// <summary>Sets the theme on the page. The page's attribute is what the stylesheet reads.</summary>
    public async Task ApplyAsync(AppTheme theme)
    {
        try
        {
            await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./js/theme.js");
            await module.InvokeVoidAsync("setDocumentTheme", Themes.CodeOf(theme));
        }
        catch (JSException)
        {
            // The page keeps the theme it has; the choice is still stored for the next visit.
        }
    }
}
