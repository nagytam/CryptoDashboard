using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Globalization;
using System.Text;
using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.History;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Components;
using CryptoDashboard.Services;

namespace CryptoDashboard.Pages;

public partial class PriceHistoryPage
{
    private const string NewestFirst = "newest";
    private const string OldestFirst = "oldest";

    private IReadOnlyList<CoinHistory> _coins = [];
    private string _symbol = "";
    private IReadOnlyList<PriceSource> _historySources = [];
    private string _sourceName = "";
    private string _order = NewestFirst;
    private PriceSource? _source;

    private CoinHistory _coin = null!;
    private IReadOnlyList<PriceHistoryRow> _rows = [];
    private List<PriceHistoryRow> _gridRows = [];
    private string _lastUpdated = "unknown";
    private string _latestCandle = "n/a";
    private string _firstCandle = "n/a";
    private string? _exportError;

    private IJSObjectReference? _download;

    protected override async Task OnInitializedAsync()
    {
        // Only the coins selected in Settings, as on the prices page, the market cap page and the simulator.
        var settings = await UserSettings.LoadAsync();
        _coins = DisplayedCoins.Selected(PriceHistory.Coins, settings.Coins);
        _historySources = DataSourceSelection.HistorySources(settings);
        _sourceName = _historySources.FirstOrDefault()?.Name ?? "";
        _symbol = _coins.FirstOrDefault()?.Symbol ?? "";
        _lastUpdated = PriceHistory.LastUpdatedUtc is { } updated
            ? updated.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC"
            : "unknown";

        Refresh();
    }

    /// <summary>
    /// Rebuilds the rows of the selected coin and source, in the selected order, and shows the first page. With no
    /// daily source selected in Settings there are no rows, because nothing can be attributed.
    /// </summary>
    private void Refresh()
    {
        _source = _historySources.FirstOrDefault(s => s.Name == _sourceName);
        var coin = _coins.FirstOrDefault(c => c.Symbol == _symbol);
        if (coin is null || _source is null)
        {
            _rows = [];
            _gridRows = [];
            return;
        }

        _coin = coin;
        // Only the embedded history has daily candles. The live feeds are listed, but they show no rows.
        _rows = PriceHistoryRows.From(coin, _source);

        _latestCandle = _rows.Count == 0 ? "n/a" : PriceFormatting.Date(_rows[^1].Date);
        _firstCandle = _rows.Count == 0 ? "n/a" : PriceFormatting.Date(_rows[0].Date);

        _gridRows = _order == OldestFirst ? _rows.ToList() : _rows.Reverse().ToList();
    }

    /// <summary>The exports always list the newest candle first, whatever order the grid shows.</summary>
    private List<PriceHistoryRow> NewestFirstRows() => _rows.Reverse().ToList();

    private async Task ExportCsvAsync()
    {
        var csv = PriceHistoryExport.ToCsv(NewestFirstRows());
        // A byte order mark tells Excel that the file is UTF-8.
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
        await SaveAsync(PriceHistoryExport.FileName(_coin.CoinSymbol, "csv"), "text/csv", bytes);
    }

    private async Task ExportExcelAsync()
    {
        var bytes = WorkbookWriter.Write($"{_coin.CoinSymbol} daily prices", NewestFirstRows());
        await SaveAsync(
            PriceHistoryExport.FileName(_coin.CoinSymbol, "xlsx"),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            bytes);
    }

    private async Task SaveAsync(string fileName, string contentType, byte[] bytes)
    {
        _exportError = null;
        try
        {
            _download ??= await JS.InvokeAsync<IJSObjectReference>("import", "./js/download.js");
            await _download.InvokeVoidAsync("saveFile", fileName, contentType, Convert.ToBase64String(bytes));
        }
        catch (JSException ex)
        {
            _exportError = $"The file could not be downloaded: {ex.Message}";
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
