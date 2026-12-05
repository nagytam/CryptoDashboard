using CryptoDashboard.Domain.Sentiment;

namespace CryptoDashboard.Application.Sentiment;

/// <summary>Port: the daily value of the Crypto Fear and Greed Index, oldest first.</summary>
public interface IFearGreedIndex
{
    IReadOnlyList<FearGreedDay> History { get; }
}
