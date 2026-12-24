using System.Text;
using CryptoDashboard.Application.Economy;
using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.Portfolio;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Risk;
using CryptoDashboard.Application.Settings;
using CryptoDashboard.Application.Stocks;
using CryptoDashboard.Components;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Portfolio;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Risk;
using CryptoDashboard.Domain.Stocks;
using CryptoDashboard.Services;
using Microsoft.AspNetCore.Components.Forms;
using static CryptoDashboard.Localization.Loc;

namespace CryptoDashboard.PageModels;

/// <summary>
/// The state and the rules of the Portfolio page, without any markup. The page binds to its properties, calls its
/// commands and shows the text it formats. It values the holdings, keeps the holdings, targets and income in storage,
/// and imports and exports them. A new instance is made for each visit to the page, and <see cref="Dispose"/> ends it.
/// </summary>
public sealed class PortfolioPageModel(
    PersonalData data,
    SettingsStore settings,
    IPriceHistory priceHistory,
    IStockMarket stockMarket,
    LivePriceService priceFeed,
    RealtimeSubscriptions subscriptions,
    IExchangeRateHistory exchangeRates,
    IRiskFreeRateHistory riskFreeRates,
    CurrencyStore currencyPreference,
    BrowserFiles files,
    TimeProvider time) : IDisposable
{
    /// <summary>The largest XML file the import reads, in bytes.</summary>
    private const long MaxImportBytes = 1024 * 1024;

    /// <summary>The currency shown when the visitor has not chosen one, if the rates have it.</summary>
    private const string DefaultValuationCurrency = "CHF";

    private string _realtimeSource = "";
    private IReadOnlyList<CoinHistory> _coins = [];
    private IReadOnlyList<Stock> _stocks = [];

    // The daily history of every feed-priced symbol: the coins and the known stocks.
    private Dictionary<string, CoinHistory> _feed = new(StringComparer.Ordinal);
    private bool _dirty;
    private bool _historyStale = true;
    private PeriodicTimer? _clock;

    // The valuation: current prices, or the prices on a past date.
    private DateOnly? _asOf;

    // The currency the values are shown in. The holdings and their prices are in US dollars; the rate day is the
    // valuation date, or the newest rate day for current prices.
    private IReadOnlyList<ExchangeRateHistory> _series = [];
    private DateOnly _rateDay;

    // The correlation with the portfolio: every coin and stock that can be picked, and the holdings that make up the portfolio.
    private IReadOnlyList<CoinHistory> _instruments = [];
    private IReadOnlyList<WeightedHistory> _correlationHoldings = [];
    private int _correlationExcluded;

    // The current values: the analysis of the holdings as they are now.
    private IReadOnlyList<HoldingLine> _now = [];
    private IReadOnlyList<(DateOnly Date, decimal Return)> _basketReturns = [];
    private IReadOnlyList<SeriesPoint> _valueSeries = [];
    private decimal? _riskFree;
    private IReadOnlyList<ConcentrationWarning> _concentration = [];
    private IReadOnlyDictionary<Guid, decimal> _targets = new Dictionary<Guid, decimal>();
    private RebalancePlan _rebalance = new([], 0m, 0m);
    private MoneyWeightedResult _moneyWeighted = new(null, 0, 0, null);
    private IReadOnlyList<IncomeEntry> _incomeEntries = [];
    private IncomeSummary _income = new(0m, null, []);
    private IReadOnlyList<HoldingLine> _lines = [];
    private PortfolioSummary _summary = new(0m, null, null, 0, 0);
    private IReadOnlyList<string> _exchanges = [];
    private IReadOnlyList<string> _institutes = [];
    private IReadOnlyList<PortfolioSlice<string>> _byInstitute = [];
    private IReadOnlyList<PortfolioSlice<HoldingKind>> _byKind = [];

    private readonly List<string> _incomeErrors = [];
    private readonly List<string> _formErrors = [];
    private List<string> _importIssues = [];
    private string? _importError;
    private string? _importSummary;
    private string? _exportError;

    /// <summary>Raised when the state changes without a user action: new stored data, or a refresh of the live prices.</summary>
    public event Action? Changed;

    public bool Loaded { get; private set; }

    /// <summary>True after a save that the browser refused, until the page is reloaded.</summary>
    public bool StoreWarning { get; private set; }

    public string Mode { get; set; } = "current";

    public DateOnly? AsOfDate { get; set; }

    public string MinDate { get; private set; } = "";

    public string MaxDate { get; private set; } = "";

    public IReadOnlyList<string> Currencies { get; private set; } = [CurrencyConversion.HubCurrency];

    public string Currency { get; set; } = CurrencyConversion.HubCurrency;

    /// <summary>The values as the Portfolio page shows them: one row per holding, valued in US dollars.</summary>
    public IReadOnlyList<HoldingLine> Lines => _lines;

    public PortfolioSummary Summary => _summary;

    public IReadOnlyList<CoinHistory> Coins => _coins;

    public IReadOnlyList<Stock> Stocks => _stocks;

    public IReadOnlyList<string> Exchanges => _exchanges;

    public IReadOnlyList<string> Institutes => _institutes;

    public IReadOnlyList<WeightedHistory> CorrelationHoldings => _correlationHoldings;

    public IReadOnlyList<CoinHistory> Instruments => _instruments;

    public int CorrelationExcluded => _correlationExcluded;

    public IReadOnlyList<HoldingLine> Now => _now;

    public IReadOnlyList<(DateOnly Date, decimal Return)> BasketReturns => _basketReturns;

    public IReadOnlyList<SeriesPoint> ValueSeries => _valueSeries;

    public decimal? RiskFreePercent => _riskFree;

    public IReadOnlyList<ConcentrationWarning> ConcentrationWarnings => _concentration;

    public IReadOnlyDictionary<Guid, decimal> Targets => _targets;

    public RebalancePlan Rebalance => _rebalance;

    public MoneyWeightedResult MoneyWeighted => _moneyWeighted;

    public IReadOnlyList<IncomeEntry> IncomeEntries => _incomeEntries;

    public IncomeSummary Income => _income;

    /// <summary>The errors of the income form, shown under it.</summary>
    public IReadOnlyList<string> IncomeErrors => _incomeErrors;

    /// <summary>The holding being edited, or null when the form adds a new one.</summary>
    public Holding? Editing { get; private set; }

    /// <summary>The errors of the holding form, shown under it.</summary>
    public IReadOnlyList<string> FormErrors => _formErrors;

    public bool ReplaceOnImport { get; set; }

    public string? ImportError => _importError;

    public string? ImportSummary => _importSummary;

    public IReadOnlyList<string> ImportIssues => _importIssues;

    public string? ExportError => _exportError;

    public bool ShowPie { get; set; }

    /// <summary>The pie chart's grouping: "institute" or "kind". Both groupings are kept up to date.</summary>
    public string PieGroup { get; set; } = "institute";

    /// <summary>The holdings, as stored in this browser.</summary>
    public IReadOnlyList<Holding> Holdings => data.Holdings;

    /// <summary>The note under the valuation controls when the values are converted, or null when they are in US dollars.</summary>
    public string? ConversionNote => Currency == CurrencyConversion.HubCurrency
        ? null
        : F("Values are converted to {0} at the exchange rate of {1}.", Currency, PriceFormatting.Date(_rateDay));

    /// <summary>The page loads the stored data and the feeds, and starts the once-a-second refresh of the live prices.</summary>
    public async Task LoadAsync()
    {
        await data.LoadAsync();
        var stored = await settings.LoadAsync();
        _realtimeSource = stored.RealtimeSource;

        _coins = priceHistory.CoinsFrom(stored.DailySource).Where(coin => coin.Latest is not null).ToList();
        _stocks = stockMarket.Stocks.Where(stock => stock.Latest is not null).ToList();
        _feed = PortfolioValue.Feed(_coins, _stocks);
        _instruments = _feed.Values.ToList();
        if (_feed.Count > 0)
        {
            MinDate = PriceFormatting.Date(_feed.Values.Min(history => history.Candles[0].Date));
        }

        MaxDate = PriceFormatting.Date(Today);
        _riskFree = RiskAnalysis.RiskFreePercent(riskFreeRates);
        Loaded = true;

        data.Changed += OnDataChanged;
        priceFeed.Changed += OnLiveChanged;

        _series = exchangeRates.Series;
        Currencies = CurrencyConversion.Currencies(_series);
        var storedCurrency = await currencyPreference.LoadAsync();
        var fallback = Currencies.Contains(DefaultValuationCurrency) ? DefaultValuationCurrency : CurrencyConversion.HubCurrency;
        Currency = storedCurrency is not null && Currencies.Contains(storedCurrency) ? storedCurrency : fallback;

        SyncSubscription();
        Recalculate();

        // Once a second, so live prices update without redrawing on every tick.
        _clock = new PeriodicTimer(TimeSpan.FromSeconds(1));
        _ = RunRefreshAsync(_clock);
    }

    /// <summary>Applies the valuation the visitor chose: the mode and, for a past day, the date.</summary>
    public void ValuationChanged()
    {
        if (Mode == "date")
        {
            // An empty date field starts from the newest candle.
            AsOfDate ??= _feed.Count > 0 ? _feed.Values.Max(history => history.Latest!.Date) : Today;
            _asOf = AsOfDate;
        }
        else
        {
            _asOf = null;
        }

        SyncSubscription();
        Recalculate();
    }

    /// <summary>Saves the currency the values are shown in, and values the holdings again in it.</summary>
    public async Task CurrencyChangedAsync()
    {
        await currencyPreference.SaveAsync(Currency);
        _historyStale = true;
        Recalculate();
    }

    /// <summary>Checks the form's holding, and stores it as a new holding or as the edited one.</summary>
    public async Task SaveAsync(HoldingDraft draft)
    {
        _formErrors.Clear();

        if (!draft.Custom && draft.Symbol.Length == 0)
        {
            _formErrors.Add(draft.Kind == HoldingKind.Stock ? T("Choose a stock.") : T("Choose a coin."));
        }
        else if (!draft.Custom && !_feed.ContainsKey(draft.Symbol))
        {
            _formErrors.Add(T("Choose a coin or stock with price history."));
        }

        var holding = new Holding(
            draft.EditingId ?? Guid.NewGuid(),
            draft.Custom ? "" : draft.Symbol,
            draft.Amount ?? 0m,
            draft.PurchaseDate,
            draft.CostPrice,
            string.IsNullOrWhiteSpace(draft.Note) ? null : draft.Note.Trim(),
            string.IsNullOrWhiteSpace(draft.Institute) ? null : draft.Institute.Trim(),
            string.IsNullOrWhiteSpace(draft.Account) ? null : draft.Account.Trim(),
            draft.Kind,
            draft.Custom && !string.IsNullOrWhiteSpace(draft.Name) ? draft.Name.Trim() : null,
            draft.Custom ? draft.ManualPrice : null,
            string.IsNullOrWhiteSpace(draft.Currency) ? CurrencyConversion.HubCurrency : draft.Currency.Trim().ToUpperInvariant(),
            string.IsNullOrWhiteSpace(draft.Isin) ? null : draft.Isin.Trim().ToUpperInvariant(),
            string.IsNullOrWhiteSpace(draft.StockExchange) ? null : draft.StockExchange.Trim());
        if (_formErrors.Count == 0)
        {
            _formErrors.AddRange(HoldingRules.Check(holding).Select(PersonalText.Problem));
        }

        if (_formErrors.Count > 0)
        {
            return;
        }

        var holdings = draft.EditingId is { } id
            ? data.Holdings.Select(existing => existing.Id == id ? holding : existing).ToList()
            : [.. data.Holdings, holding];

        StoreWarning = !await data.SetHoldingsAsync(holdings);
        ResetForm();
    }

    /// <summary>Starts editing a holding. The page then moves the focus to the form.</summary>
    public void BeginEdit(Holding holding)
    {
        Editing = holding;
        _formErrors.Clear();
    }

    public void ResetForm()
    {
        Editing = null;
        _formErrors.Clear();
    }

    /// <summary>Deletes a holding after the visitor confirms, with the targets and income that belonged to it.</summary>
    public async Task DeleteAsync(Guid id)
    {
        if (!await files.ConfirmAsync(T("Delete this holding?")))
        {
            return;
        }

        StoreWarning = !await data.SetHoldingsAsync(data.Holdings.Where(holding => holding.Id != id).ToList());
        await PruneAsync();
        if (Editing?.Id == id)
        {
            ResetForm();
        }
    }

    /// <summary>Sets the target share of a holding; a null target removes it, and a target is kept between 0 and 100.</summary>
    public async Task SetTargetAsync(Guid id, decimal? percent)
    {
        var targets = data.Targets.Where(target => target.HoldingId != id).ToList();
        if (percent is { } value)
        {
            targets.Add(new PortfolioTarget(id, Math.Clamp(value, 0m, 100m)));
        }

        StoreWarning = !await data.SetTargetsAsync(targets);
    }

    /// <summary>Checks a payment the income form holds, and records it when it is valid. True when it was recorded.</summary>
    public async Task<bool> AddIncomeAsync(IncomeDraft draft)
    {
        _incomeErrors.Clear();
        if (draft.Date is null)
        {
            _incomeErrors.Add(T("Enter the date of the payment."));
        }

        if (draft.Amount is null)
        {
            _incomeErrors.Add(T("Enter the amount of the payment."));
        }

        if (_incomeErrors.Count > 0)
        {
            return false;
        }

        var entry = new IncomeEntry(
            Guid.NewGuid(),
            draft.HoldingId,
            draft.Date!.Value,
            draft.Amount!.Value,
            draft.Kind,
            string.IsNullOrWhiteSpace(draft.Note) ? null : draft.Note.Trim());
        var holding = data.Holdings.FirstOrDefault(candidate => candidate.Id == draft.HoldingId);
        _incomeErrors.AddRange(IncomeTracking.Check(entry, holding, Today).Select(IncomeProblemText));
        if (_incomeErrors.Count > 0)
        {
            return false;
        }

        StoreWarning = !await data.SetIncomeAsync([.. data.Income, entry]);
        return true;
    }

    public async Task DeleteIncomeAsync(Guid id)
    {
        if (await files.ConfirmAsync(T("Delete this payment?")))
        {
            StoreWarning = !await data.SetIncomeAsync(data.Income.Where(entry => entry.Id != id).ToList());
        }
    }

    /// <summary>
    /// Saves the holdings in the chosen format. CSV, OFX, QFX and QIF write the holdings as the page values them, in US
    /// dollars; XML writes the stored holdings as they are.
    /// </summary>
    public async Task ExportAsync(PortfolioFormat format)
    {
        _exportError = null;
        var bytes = format switch
        {
            PortfolioFormat.Csv => HoldingsCsv.ToFileBytes(HoldingsCsv.ToCsv(_lines)),
            PortfolioFormat.Ofx or PortfolioFormat.Qfx => Encoding.UTF8.GetBytes(HoldingsOfx.Export(_lines, DateTime.UtcNow)),
            PortfolioFormat.Qif => Encoding.UTF8.GetBytes(HoldingsQif.Export(_lines)),
            _ => Encoding.UTF8.GetBytes(HoldingsXml.Export(data.Holdings)),
        };
        _exportError = await files.SaveFileAsync(PortfolioFormats.FileName(format, Today), PortfolioFormats.MediaType(format), bytes);
    }

    /// <summary>
    /// Reads an exported file and adds its holdings. The format is taken from the file name. With "replace" the current
    /// holdings are removed, after the visitor confirms; a cancelled dialog changes nothing.
    /// </summary>
    public async Task ImportAsync(InputFileChangeEventArgs args)
    {
        _importError = null;
        _importSummary = null;
        _importIssues = [];

        if (!PortfolioFormats.TryFromFileName(args.File.Name, out var format))
        {
            _importError = T("Choose a .xml, .csv, .ofx, .qfx or .qif file.");
            return;
        }

        string text;
        try
        {
            using var reader = new StreamReader(args.File.OpenReadStream(MaxImportBytes), Encoding.UTF8);
            text = await reader.ReadToEndAsync();
        }
        catch (IOException)
        {
            _importError = F("The file is larger than {0} KB.", MaxImportBytes / 1024);
            return;
        }

        var known = new Dictionary<string, HoldingKind>(StringComparer.Ordinal);
        foreach (var coin in _coins)
        {
            known[coin.Symbol] = HoldingKind.Coin;
        }

        foreach (var stock in _stocks)
        {
            known.TryAdd(stock.Symbol, HoldingKind.Stock);
        }

        var result = PortfolioFormats.Import(format, text, known);
        var fileProblem = result.Issues.FirstOrDefault(issue => issue.Problem is ImportProblem.MalformedXml or ImportProblem.WrongRoot
            or ImportProblem.MissingColumn or ImportProblem.NotThisFormat);
        if (fileProblem is not null)
        {
            _importError = PersonalText.Issue(fileProblem);
            return;
        }

        if (ReplaceOnImport && result.Holdings.Count == 0)
        {
            _importError = T("No valid holding was found, so the current holdings were kept.");
            return;
        }

        // Replacing removes every stored holding, so the user confirms first; a cancelled dialog changes nothing.
        if (ReplaceOnImport && data.Holdings.Count > 0
            && !await files.ConfirmAsync(F("Replace the current holdings? {0} will be removed and cannot be restored. Export them first to keep a copy.",
                HoldingCount(data.Holdings.Count))))
        {
            _importSummary = T("Import cancelled. The holdings were not changed.");
            return;
        }

        var merge = HoldingsMerge.Merge(data.Holdings, result.Holdings, ReplaceOnImport);
        StoreWarning = !await data.SetHoldingsAsync(merge.Holdings);
        await PruneAsync();
        _importIssues = result.Issues.Select(PersonalText.Issue).ToList();
        _importSummary = F("Imported {0}, {1} already held and skipped, {2} rejected.",
            HoldingCount(merge.Added), merge.Skipped, result.Issues.Count);
    }

    /// <summary>The name of a holding as the page shows it: the feed's name for a priced holding, the typed name for a custom one.</summary>
    public string HoldingName(Holding holding) => holding.IsCustom ? holding.Name ?? "" : NameOf(holding.Symbol);

    /// <summary>The name of a coin or stock from its symbol, or the ticker when the feed does not have it.</summary>
    public string NameOf(string symbol) =>
        _feed.TryGetValue(symbol, out var history) ? history.Name : PersonalText.Ticker(symbol);

    /// <summary>The amount in the display currency, without the code; "n/a" when there is no value or no rate.</summary>
    public string Amount(decimal? usd) =>
        usd is { } value && Converted(value) is { } text ? text : T("n/a");

    private static string PlusSign(decimal value) => value >= 0 ? "+" : "";

    /// <summary>A profit or loss in the display currency, with a sign, for a table cell.</summary>
    public string SignedAmount(decimal? usd) =>
        usd is { } value && Converted(value) is { } text ? PlusSign(value) + text : T("n/a");

    /// <summary>An amount in the display currency with its code, for the summary cards.</summary>
    public string Money(decimal? usd) =>
        usd is { } value && Converted(value) is { } text ? text + " " + Currency : T("n/a");

    /// <summary>A profit or loss in the display currency, with a sign and the code, for the summary cards.</summary>
    public string SignedMoney(decimal? usd) =>
        usd is { } value && Converted(value) is { } text ? PlusSign(value) + text + " " + Currency : T("n/a");

    /// <summary>
    /// A holding's price in the currency it is quoted in on its market, for a table cell, when that is not the valuation
    /// currency. Null when the two currencies are the same, or when the rate is missing.
    /// </summary>
    public string? OriginalPrice(HoldingLine line)
    {
        if (line.Status != HoldingStatus.Priced || line.Price is not { } price)
        {
            return null;
        }

        var currency = HoldingRules.PriceCurrency(line.Holding);
        if (currency == Currency)
        {
            return null;
        }

        var day = price.Date ?? _rateDay;
        var original = CurrencyConversion.ConvertAmount(_series, price.Price, CurrencyConversion.HubCurrency, currency, day);
        return original is { } value ? PriceFormatting.Price(value) + " " + currency : null;
    }

    public string ValuationLabel() =>
        _asOf is { } date ? F("Prices on {0}", PriceFormatting.Date(date)) : T("Current prices, live where streamed");

    public string ProfitClass() => _summary.ProfitLoss switch
    {
        null => "",
        >= 0 => "is-up",
        _ => "is-down",
    };

    public string PercentOfCost() =>
        _summary.Cost is { } cost && cost > 0 && _summary.ProfitLoss is { } profit
            ? PriceFormatting.Percent(profit / cost * 100m)
            : T("n/a");

    /// <summary>The pie slices of the chosen grouping, with their values in the valuation currency.</summary>
    public List<PieSlice> PieSlices() =>
        PieGroup == "kind"
            ? _byKind.Select(slice => new PieSlice(KindLabel(slice.Key), slice.Share, Amount(slice.Value), slice.Count)).ToList()
            : _byInstitute.Select(slice => new PieSlice(
                slice.Key.Length == 0 ? T("No institute") : slice.Key, slice.Share, Amount(slice.Value), slice.Count)).ToList();

    public string GroupHeader() => PieGroup == "kind" ? T("Investment type") : T("Institute");

    public static string KindLabel(HoldingKind kind) => kind switch
    {
        HoldingKind.Stock => T("Stock"),
        HoldingKind.Fund => T("Fund"),
        _ => T("Coin"),
    };

    /// <summary>The value of a payment in the valuation currency, at the rate of its day; "n/a" when the rate is missing.</summary>
    public string IncomeValueOf(IncomeEntry entry)
    {
        var holding = data.Holdings.FirstOrDefault(candidate => candidate.Id == entry.HoldingId);
        return holding is null ? T("n/a") : Amount(IncomeTracking.ToUsd(entry, holding, _series));
    }

    public static string HoldingCount(int count) => count == 1 ? T("1 holding") : F("{0} holdings", count);

    /// <summary>Stops the feeds and the refresh. The page calls it when it is left.</summary>
    public void Dispose()
    {
        data.Changed -= OnDataChanged;
        priceFeed.Changed -= OnLiveChanged;
        subscriptions.Clear(RealtimeOwners.Portfolio);
        _clock?.Dispose();
        _clock = null;
    }

    private DateOnly Today => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

    private void OnDataChanged()
    {
        _historyStale = true;
        SyncSubscription();
        Recalculate();
        Changed?.Invoke();
    }

    private void OnLiveChanged() => _dirty = true;

    private async Task RunRefreshAsync(PeriodicTimer timer)
    {
        try
        {
            while (await timer.WaitForNextTickAsync())
            {
                if (_dirty)
                {
                    _dirty = false;
                    Recalculate();
                    Changed?.Invoke();
                }
            }
        }
        catch (ObjectDisposedException)
        {
            // The page was left, so there is nothing left to refresh.
        }
    }

    /// <summary>Streams the held coins while the valuation is at current prices, and stops when it is on a date.</summary>
    private void SyncSubscription()
    {
        if (_asOf is null && _realtimeSource.Length > 0)
        {
            // Only coins are streamed: a stock or a custom holding has no live feed.
            subscriptions.Set(RealtimeOwners.Portfolio,
                data.Holdings.Where(holding => holding.Kind == HoldingKind.Coin && !holding.IsCustom).Select(holding => holding.Symbol),
                [_realtimeSource]);
        }
        else
        {
            subscriptions.Clear(RealtimeOwners.Portfolio);
        }
    }

    /// <summary>Values every holding with the price chosen for the valuation, and rebuilds the analysis that depends on it.</summary>
    private void Recalculate()
    {
        var today = Today;
        _rateDay = _asOf ?? CurrencyConversion.LatestDate(_series) ?? today;
        var prices = _asOf is { } date
            ? PriceOnDate(date)
            : PortfolioValue.Prices(data.Holdings, _feed, priceFeed.Latest, _series);

        _lines = PortfolioValuation.Value(data.Holdings, prices, _asOf, _series, _rateDay);
        _summary = PortfolioValuation.Summarise(_lines);
        _exchanges = HoldingRules.Suggestions(data.Holdings.Select(holding => holding.StockExchange));
        _institutes = HoldingRules.Suggestions(data.Holdings.Select(holding => holding.Institute));
        _byInstitute = PortfolioBreakdown.ByInstitute(_lines);
        _byKind = PortfolioBreakdown.ByKind(_lines);

        // The correlation basket is the holdings at their current prices, even when the valuation is on a past date, so the
        // weights are the values now. A custom holding has no price history, so it is not in the basket.
        // The cost of each holding is converted at the rate of its purchase date, so the rates and the latest rate day are passed.
        var now = PortfolioValuation.Value(
            data.Holdings,
            PortfolioValue.Prices(data.Holdings, _feed, priceFeed.Latest, _series),
            null,
            _series,
            CurrencyConversion.LatestDate(_series) ?? today);
        _correlationHoldings = now
            .Where(line => line.Status == HoldingStatus.Priced && line.Value is > 0m && !line.Holding.IsCustom && _feed.ContainsKey(line.Holding.Symbol))
            .Select(line => new WeightedHistory(_feed[line.Holding.Symbol], line.Value!.Value))
            .ToList();
        _correlationExcluded = data.Holdings.Count - _correlationHoldings.Count;

        // The analysis of the holdings as they are now: the trades, the warnings, the return and the income.
        _now = now;
        _concentration = Concentration.Check(now);
        _targets = data.Targets.GroupBy(target => target.HoldingId).ToDictionary(group => group.Key, group => group.Last().Percent);
        _rebalance = Rebalancing.Plan(now, data.Targets);
        _moneyWeighted = MoneyWeightedReturn.For(now, data.Income, _series, today);
        _income = IncomeTracking.Summarise(data.Income, now, _series, today);
        _incomeEntries = data.Income.OrderByDescending(entry => entry.Date).ToList();
        if (_historyStale)
        {
            RebuildHistory(today);
        }
    }

    /// <summary>
    /// The value over time and the daily returns of the basket. They depend on the holdings and the currency, not on the
    /// live prices, so they are rebuilt only when those change.
    /// </summary>
    private void RebuildHistory(DateOnly today)
    {
        _historyStale = false;
        _basketReturns = PortfolioCorrelation.BasketReturns(_correlationHoldings);

        _valueSeries = PortfolioHistory.Build(data.Holdings, _feed, _series, today)
            .Select(point => (point.Date, Converted: CurrencyConversion.ConvertAmount(_series, point.Value, CurrencyConversion.HubCurrency, Currency, point.Date)))
            .Where(point => point.Converted is not null)
            .Select(point => new SeriesPoint(point.Date, point.Converted!.Value))
            .ToList();
    }

    /// <summary>
    /// The close on or before the date for each feed-priced holding, for a valuation on a past day. A custom holding has
    /// no past price, so it is not priced.
    /// </summary>
    private Dictionary<string, HoldingPrice> PriceOnDate(DateOnly date)
    {
        var prices = new Dictionary<string, HoldingPrice>(StringComparer.Ordinal);
        foreach (var holding in data.Holdings.Where(holding => !holding.IsCustom))
        {
            if (_feed.TryGetValue(holding.Symbol, out var history) && PortfolioValuation.PriceOn(history, date) is { } price)
            {
                prices[HoldingRules.PriceKey(holding)] = price;
            }
        }

        return prices;
    }

    /// <summary>Drops the targets and the income of holdings that are no longer held, so they do not pile up in storage.</summary>
    private async Task PruneAsync()
    {
        var held = data.Holdings.Select(holding => holding.Id).ToHashSet();
        if (data.Targets.Any(target => !held.Contains(target.HoldingId)))
        {
            await data.SetTargetsAsync(data.Targets.Where(target => held.Contains(target.HoldingId)).ToList());
        }

        if (data.Income.Any(entry => !held.Contains(entry.HoldingId)))
        {
            await data.SetIncomeAsync(data.Income.Where(entry => held.Contains(entry.HoldingId)).ToList());
        }
    }

    private static string IncomeProblemText(IncomeProblem problem) => problem switch
    {
        IncomeProblem.HoldingMissing => T("Choose the holding that paid the income."),
        IncomeProblem.AmountNotPositive => T("The amount must be more than zero."),
        IncomeProblem.DateInFuture => T("The date cannot be in the future."),
        IncomeProblem.DateBeforePurchase => T("The date is before the holding was bought."),
        _ => F("The note can be at most {0} characters.", HoldingRules.MaxNoteLength),
    };

    /// <summary>The amount in the display currency, without the code; null when the rate day has no rate.</summary>
    private string? Converted(decimal usd)
    {
        var value = CurrencyConversion.ConvertAmount(_series, usd, CurrencyConversion.HubCurrency, Currency, _rateDay);
        return value is { } converted ? PriceFormatting.Price(converted) : null;
    }
}
