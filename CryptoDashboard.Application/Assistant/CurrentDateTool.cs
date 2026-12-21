using System.Text.Json;
using CryptoDashboard.Application.Formatting;

namespace CryptoDashboard.Application.Assistant;

/// <summary>Today's date, so the model does not have to guess it. A language model cannot know the date on its own.</summary>
public sealed class CurrentDateTool(TimeProvider time) : IAiTool
{
    public string Name => "get_current_date";

    public string Description =>
        "Gets today's date in UTC, with the weekday. Call this before answering anything that depends on " +
        "the current date, such as 'how many days until year end', 'the latest data', or 'this month'.";

    public IReadOnlyList<AiToolParameter> Parameters => [];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var weekday = today.ToDateTime(TimeOnly.MinValue).DayOfWeek;

        return Task.FromResult($"Today is {PriceFormatting.Date(today)} ({weekday}), in UTC.");
    }
}
