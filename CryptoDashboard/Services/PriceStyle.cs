namespace CryptoDashboard.Services;

/// <summary>Bootstrap colour classes for price changes.</summary>
public static class PriceStyle
{
    public static string ChangeClass(decimal? percent) =>
        percent is null ? "text-muted" : percent >= 0 ? "text-success" : "text-danger";
}
