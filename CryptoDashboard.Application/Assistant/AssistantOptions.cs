namespace CryptoDashboard.Application.Assistant;

/// <summary>Behaviour of the assistant that does not depend on which model answers.</summary>
public sealed record AssistantOptions
{
    /// <summary>How many rounds of tool calls one question may take before the assistant gives up.</summary>
    public int MaxToolRounds { get; init; } = 5;
}
