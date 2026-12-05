namespace CryptoDashboard.Domain.Derivatives;

/// <summary>
/// The forced closings of the leveraged positions of one coin on one exchange in one hour, in one price band.
/// <see cref="Price"/> is the lower edge of the band, in US dollars. A long liquidation is a long position that the exchange
/// closed by selling; a short liquidation is a short position that it closed by buying. Values are in US dollars.
/// </summary>
/// <remarks>
/// The rows are the liquidation orders the source showed when the updater last ran, so an hour the updater did not reach
/// in full holds only part of its liquidations. The page says so.
/// </remarks>
public sealed record LiquidationBucket(DateTime Hour, string Symbol, decimal Price, decimal LongUsd, decimal ShortUsd)
{
    public DateOnly Date => DateOnly.FromDateTime(Hour);

    public decimal TotalUsd => LongUsd + ShortUsd;
}

/// <summary>The liquidations of one coin on one day.</summary>
public sealed record LiquidationDayTotal(DateOnly Date, decimal LongUsd, decimal ShortUsd)
{
    public decimal TotalUsd => LongUsd + ShortUsd;
}

/// <summary>A grid of liquidation values: one column per day, one row per price band, highest price first.</summary>
/// <param name="Dates">The day of each column, oldest first.</param>
/// <param name="Bands">The lower and upper edge of each row, highest first.</param>
/// <param name="Values">The USD liquidated in each cell, by row then column.</param>
public sealed record LiquidationHeatmap(IReadOnlyList<DateOnly> Dates, IReadOnlyList<(decimal Low, decimal High)> Bands, IReadOnlyList<IReadOnlyList<decimal>> Values)
{
    /// <summary>The largest value in the grid, or zero when the grid is empty.</summary>
    public decimal Maximum => Values.Count == 0 ? 0m : Values.Max(row => row.Count == 0 ? 0m : row.Max());
}
