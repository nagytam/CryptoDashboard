using System.Globalization;

namespace CryptoDashboard.Services;

/// <summary>
/// The regular weekday trading session of the exchanges of a country, in the local time of that country.
/// <see cref="SundayToThursday"/> marks the Gulf states and Egypt, which trade from Sunday to Thursday.
/// </summary>
public sealed record TradingSession(string TimeZoneId, TimeOnly Open, TimeOnly Close, bool SundayToThursday = false);

/// <summary>
/// Whether an exchange is open at an instant, when it last closed, when it closes if it is open,
/// and when it next opens.
/// </summary>
public sealed record MarketState(bool IsOpen, DateTimeOffset? LastClose, DateTimeOffset? CloseAt, DateTimeOffset NextOpen);

/// <summary>
/// The regular trading hours of the stock exchanges, by country, and the open or closed state they imply.
/// Lunch breaks, public holidays and extended sessions are not modelled.
/// </summary>
public static class StockExchangeSchedule
{
    private static readonly IReadOnlyDictionary<string, TradingSession> Sessions = new Dictionary<string, TradingSession>
    {
        ["US"] = new("America/New_York", new(9, 30), new(16, 0)),
        ["CA"] = new("America/Toronto", new(9, 30), new(16, 0)),
        ["BR"] = new("America/Sao_Paulo", new(10, 0), new(17, 0)),
        ["MX"] = new("America/Mexico_City", new(8, 30), new(15, 0)),
        ["CL"] = new("America/Santiago", new(9, 30), new(16, 0)),
        ["CO"] = new("America/Bogota", new(9, 30), new(16, 0)),
        ["PE"] = new("America/Lima", new(9, 0), new(14, 0)),
        ["PA"] = new("America/Panama", new(8, 0), new(15, 0)),
        ["JM"] = new("America/Jamaica", new(9, 0), new(15, 0)),
        ["CR"] = new("America/Costa_Rica", new(9, 30), new(15, 30)),
        ["BM"] = new("Atlantic/Bermuda", new(9, 30), new(16, 0)),
        ["CN"] = new("Asia/Shanghai", new(9, 30), new(15, 0)),
        ["JP"] = new("Asia/Tokyo", new(9, 0), new(15, 30)),
        ["HK"] = new("Asia/Hong_Kong", new(9, 30), new(16, 0)),
        ["KR"] = new("Asia/Seoul", new(9, 0), new(15, 30)),
        ["IN"] = new("Asia/Kolkata", new(9, 15), new(15, 30)),
        ["TW"] = new("Asia/Taipei", new(9, 0), new(13, 30)),
        ["AU"] = new("Australia/Sydney", new(10, 0), new(16, 0)),
        ["KZ"] = new("Asia/Almaty", new(10, 0), new(17, 0)),
        ["NZ"] = new("Pacific/Auckland", new(10, 0), new(16, 45)),
        ["SG"] = new("Asia/Singapore", new(9, 0), new(17, 0)),
        ["ID"] = new("Asia/Jakarta", new(9, 0), new(16, 0)),
        ["TH"] = new("Asia/Bangkok", new(10, 0), new(16, 30)),
        ["MY"] = new("Asia/Kuala_Lumpur", new(9, 0), new(17, 0)),
        ["VN"] = new("Asia/Ho_Chi_Minh", new(9, 0), new(15, 0)),
        ["PH"] = new("Asia/Manila", new(9, 30), new(15, 30)),
        ["PK"] = new("Asia/Karachi", new(9, 30), new(15, 30)),
        ["UZ"] = new("Asia/Tashkent", new(10, 0), new(15, 0)),
        ["BD"] = new("Asia/Dhaka", new(10, 0), new(14, 30)),
        ["LK"] = new("Asia/Colombo", new(9, 30), new(14, 30)),
        ["AZ"] = new("Asia/Baku", new(10, 0), new(18, 0)),
        ["BT"] = new("Asia/Thimphu", new(10, 0), new(15, 0)),
        ["EU"] = new("Europe/Paris", new(9, 0), new(17, 30)),
        ["SA"] = new("Asia/Riyadh", new(10, 0), new(15, 0), SundayToThursday: true),
        ["CH"] = new("Europe/Zurich", new(9, 0), new(17, 30)),
        ["DE"] = new("Europe/Berlin", new(9, 0), new(17, 30)),
        ["SE"] = new("Europe/Stockholm", new(9, 0), new(17, 30)),
        ["ZA"] = new("Africa/Johannesburg", new(9, 0), new(17, 0)),
        ["ES"] = new("Europe/Madrid", new(9, 0), new(17, 30)),
        ["AE"] = new("Asia/Dubai", new(10, 0), new(15, 0)),
        ["IL"] = new("Asia/Jerusalem", new(10, 0), new(17, 25)),
        ["TR"] = new("Europe/Istanbul", new(10, 0), new(18, 0)),
        ["AT"] = new("Europe/Vienna", new(9, 0), new(17, 30)),
        ["PL"] = new("Europe/Warsaw", new(9, 0), new(17, 5)),
        ["QA"] = new("Asia/Qatar", new(9, 30), new(14, 30), SundayToThursday: true),
        ["KW"] = new("Asia/Kuwait", new(9, 30), new(15, 0), SundayToThursday: true),
        ["GR"] = new("Europe/Athens", new(10, 20), new(17, 20)),
        ["NG"] = new("Africa/Lagos", new(10, 0), new(14, 30)),
        ["MA"] = new("Africa/Casablanca", new(9, 30), new(15, 30)),
        ["LU"] = new("Europe/Luxembourg", new(9, 0), new(17, 30)),
        ["RO"] = new("Europe/Bucharest", new(10, 0), new(17, 0)),
        ["HU"] = new("Europe/Budapest", new(9, 0), new(17, 0)),
        ["EG"] = new("Africa/Cairo", new(10, 0), new(14, 30), SundayToThursday: true),
        ["CZ"] = new("Europe/Prague", new(9, 0), new(17, 0)),
        ["JO"] = new("Asia/Amman", new(10, 0), new(15, 0)),
        ["HR"] = new("Europe/Zagreb", new(9, 30), new(15, 30)),
        ["CY"] = new("Asia/Nicosia", new(10, 0), new(17, 0)),
        ["CI"] = new("Africa/Abidjan", new(9, 0), new(15, 0)),
        ["GH"] = new("Africa/Accra", new(10, 0), new(15, 30)),
        ["SI"] = new("Europe/Ljubljana", new(9, 0), new(16, 0)),
        ["TZ"] = new("Africa/Dar_es_Salaam", new(9, 0), new(15, 0)),
        ["BG"] = new("Europe/Sofia", new(10, 0), new(17, 0)),
        ["TN"] = new("Africa/Tunis", new(9, 0), new(15, 0)),
        ["ZM"] = new("Africa/Lusaka", new(8, 30), new(14, 30)),
        ["MU"] = new("Indian/Mauritius", new(9, 30), new(15, 0)),
        ["MT"] = new("Europe/Malta", new(9, 0), new(17, 0)),
        ["BY"] = new("Europe/Minsk", new(10, 0), new(18, 0)),
        ["PS"] = new("Asia/Hebron", new(10, 0), new(14, 0), SundayToThursday: true),
        ["RW"] = new("Africa/Kigali", new(9, 0), new(15, 0)),
        ["NA"] = new("Africa/Windhoek", new(9, 0), new(15, 0)),
        ["SK"] = new("Europe/Bratislava", new(9, 0), new(17, 0)),
        ["BH"] = new("Asia/Bahrain", new(9, 30), new(14, 30)),
    };

    /// <summary>The regular session of an exchange, or null when its country has none recorded.</summary>
    public static TradingSession? SessionOf(StockExchange exchange) =>
        Sessions.TryGetValue(exchange.Country, out var session) ? session : null;

    /// <summary>The state of an exchange at <paramref name="now"/>, or null when its country has no recorded session.</summary>
    public static MarketState? Evaluate(StockExchange exchange, DateTimeOffset now)
    {
        if (SessionOf(exchange) is not { } session)
        {
            return null;
        }

        var zone = TimeZoneInfo.FindSystemTimeZoneById(session.TimeZoneId);
        var localToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);

        var isOpen = false;
        DateTimeOffset? lastClose = null;
        DateTimeOffset? closeAt = null;
        DateTimeOffset? nextOpen = null;

        // Two weeks either side of today cover the longest run of non-trading days.
        for (var offset = -7; offset <= 7; offset++)
        {
            var day = localToday.AddDays(offset);
            if (!Trades(session, day.DayOfWeek))
            {
                continue;
            }

            var open = ToUtc(day, session.Open, zone);
            var close = ToUtc(day, session.Close, zone);

            if (open <= now && now < close)
            {
                isOpen = true;
                closeAt = close;
            }

            if (close <= now && (lastClose is null || close > lastClose))
            {
                lastClose = close;
            }

            if (open > now && (nextOpen is null || open < nextOpen))
            {
                nextOpen = open;
            }
        }

        return nextOpen is null ? null : new MarketState(isOpen, lastClose, closeAt, nextOpen.Value);
    }

    /// <summary>The trading hours in the exchange's local time, such as "09:30–16:00".</summary>
    public static string HoursOf(TradingSession session) =>
        session.Open.ToString("HH:mm", CultureInfo.InvariantCulture) + "–" +
        session.Close.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>An instant in the exchange's local time, such as "Thu 16:00", in the current culture.</summary>
    public static string FormatLocal(DateTimeOffset instant, TradingSession session)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(session.TimeZoneId);
        return TimeZoneInfo.ConvertTime(instant, zone).ToString("ddd HH:mm", CultureInfo.CurrentCulture);
    }

    private static bool Trades(TradingSession session, DayOfWeek day) =>
        session.SundayToThursday
            ? day is not (DayOfWeek.Friday or DayOfWeek.Saturday)
            : day is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    private static DateTimeOffset ToUtc(DateOnly day, TimeOnly time, TimeZoneInfo zone) =>
        new(TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(time), zone), TimeSpan.Zero);
}
