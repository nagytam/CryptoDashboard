using System.Text.Json;

namespace CryptoUpdater;

/// <summary>
/// The largest XRP account, from XRPScan's balance list (https://api.xrpscan.com/api/v1/balances). The list is the 10,000
/// largest accounts, largest first, in whole XRP. XRP has no contract accounts.
/// </summary>
internal sealed class XrpScanHolderSource(HttpClient http) : IHolderSource
{
    public const string Endpoint = "https://api.xrpscan.com/api/v1/balances";

    public string Symbol => "XRP";

    public string SourceName => "XRPScan";

    public async Task<TopHolder> FetchTopAsync()
    {
        var json = await http.GetStringAsync(Endpoint);
        return ParseTop(json);
    }

    /// <summary>Reads the first account of the list, which holds the largest balance.</summary>
    internal static TopHolder ParseTop(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array || document.RootElement.GetArrayLength() == 0)
        {
            throw new FormatException("XRPScan returned no accounts.");
        }

        var top = document.RootElement[0];
        var address = top.GetProperty("account").GetString()
            ?? throw new FormatException("XRPScan returned an account without an address.");
        var balance = top.GetProperty("balance").GetDecimal();
        string? label = null;
        if (top.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.Object
            && name.TryGetProperty("name", out var nameText) && nameText.ValueKind == JsonValueKind.String)
        {
            label = nameText.GetString();
        }

        return new TopHolder(address, balance, label, IsContract: false);
    }
}
