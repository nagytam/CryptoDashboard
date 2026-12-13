namespace CryptoDashboard.Services;

/// <summary>Bootstrap colour classes for price changes.</summary>
public static class PriceStyle
{
    public static string ChangeClass(decimal? percent) =>
        percent switch
        {
            null => "text-muted",
            >= 0 => "text-success",
            _ => "text-danger",
        };
}
