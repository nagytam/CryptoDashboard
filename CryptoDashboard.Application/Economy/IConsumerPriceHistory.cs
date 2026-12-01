using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Application.Economy;

/// <summary>Port: where the consumer price index history comes from. The infrastructure layer decides how it is stored.</summary>
public interface IConsumerPriceHistory
{
    /// <summary>The US consumer price index for all urban consumers (CPIAUCSL), or null when no data is available.</summary>
    ConsumerPriceHistory? UsCpi { get; }
}
