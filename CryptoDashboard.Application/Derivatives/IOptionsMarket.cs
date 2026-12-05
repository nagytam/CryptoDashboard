using CryptoDashboard.Domain.Derivatives;

namespace CryptoDashboard.Application.Derivatives;

/// <summary>Port: the daily options figures of each currency, oldest first. The infrastructure layer decides where they come from.</summary>
public interface IOptionsMarket
{
    IReadOnlyList<OptionsDay> History { get; }
}
