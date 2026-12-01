namespace CryptoDashboard.Components;

/// <summary>One row of the recent ticks table, formatted for display.</summary>
public sealed record TickRow(string Time, string Price, string Change, string Source, string Icon, string ColorClass);
