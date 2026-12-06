namespace CryptoDashboard.Components;

/// <summary>
/// One slice of the portfolio pie chart, already named and formatted by the page: its label, its share of the total
/// from 0 to 1, its value in the valuation currency as text, and how many holdings it covers.
/// </summary>
public sealed record PieSlice(string Label, decimal Share, string AmountText, int Count);
