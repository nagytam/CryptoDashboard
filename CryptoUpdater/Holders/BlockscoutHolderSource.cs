using System.Globalization;
using System.Numerics;
using System.Text.Json;

namespace CryptoUpdater;

/// <summary>
/// The largest Ethereum account, from the Blockscout explorer's address list sorted by balance
/// (https://eth.blockscout.com/api/v2/addresses?sort=balance&amp;order=desc). Balances are in wei and are converted to ETH.
/// </summary>
internal sealed class BlockscoutHolderSource(HttpClient http) : IHolderSource
{
    public const string Endpoint = "https://eth.blockscout.com/api/v2/addresses?sort=balance&order=desc";

    private const int WeiPerEthDigits = 18;

    public string Symbol => "ETH";

    public string SourceName => "Blockscout";

    public async Task<TopHolder> FetchTopAsync()
    {
        var json = await http.GetStringAsync(Endpoint);
        return ParseTop(json);
    }

    /// <summary>Reads the first address of the list, which holds the largest balance.</summary>
    internal static TopHolder ParseTop(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("items", out var items) || items.GetArrayLength() == 0)
        {
            throw new FormatException("Blockscout returned no addresses.");
        }

        var top = items[0];
        var address = top.GetProperty("hash").GetString()
            ?? throw new FormatException("Blockscout returned an address without a hash.");
        var wei = BigInteger.Parse(top.GetProperty("coin_balance").GetString()
            ?? throw new FormatException("Blockscout returned an address without a balance."), CultureInfo.InvariantCulture);
        var balance = (decimal)wei / (decimal)BigInteger.Pow(10, WeiPerEthDigits);
        var isContract = top.TryGetProperty("is_contract", out var contract) && contract.ValueKind == JsonValueKind.True;

        // The label is the name service name, else the first tag's name the explorer gives the account.
        string? label = null;
        if (top.TryGetProperty("ens_domain_name", out var ens) && ens.ValueKind == JsonValueKind.String)
        {
            label = ens.GetString();
        }
        else if (top.TryGetProperty("metadata", out var metadata) && metadata.ValueKind == JsonValueKind.Object
                 && metadata.TryGetProperty("tags", out var tags) && tags.ValueKind == JsonValueKind.Array && tags.GetArrayLength() > 0
                 && tags[0].TryGetProperty("name", out var tagName) && tagName.ValueKind == JsonValueKind.String)
        {
            label = tagName.GetString();
        }

        return new TopHolder(address, balance, label, isContract);
    }
}
