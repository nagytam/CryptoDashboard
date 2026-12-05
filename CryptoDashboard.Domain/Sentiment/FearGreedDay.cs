namespace CryptoDashboard.Domain.Sentiment;

/// <summary>One day of the Crypto Fear and Greed Index, from 0 (extreme fear) to 100 (extreme greed).</summary>
public sealed record FearGreedDay(DateOnly Date, int Value);

/// <summary>The labels of the index, by the bands the index publishes.</summary>
public enum FearGreedLevel
{
    ExtremeFear,
    Fear,
    Neutral,
    Greed,
    ExtremeGreed,
}

public static class FearGreedClassifier
{
    /// <summary>The label of a value: 0–24 extreme fear, 25–44 fear, 45–54 neutral, 55–74 greed, 75–100 extreme greed.</summary>
    public static FearGreedLevel Classify(int value) => value switch
    {
        < 25 => FearGreedLevel.ExtremeFear,
        < 45 => FearGreedLevel.Fear,
        < 55 => FearGreedLevel.Neutral,
        < 75 => FearGreedLevel.Greed,
        _ => FearGreedLevel.ExtremeGreed,
    };
}
