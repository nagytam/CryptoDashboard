using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CryptoDashboard.Pages;

public partial class GeminiNano
{
    // The page was renamed to the generic AI model page. Old links and bookmarks land there.
    protected override void OnInitialized() => Navigation.NavigateTo("ai-model", replace: true);
}
