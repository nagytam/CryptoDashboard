namespace CryptoDashboard.Components;

/// <summary>One point of a time series: the day and its value.</summary>
public sealed record SeriesPoint(DateOnly Date, decimal Value);
