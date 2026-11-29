namespace CryptoDashboard.Application.AiModels;

/// <summary>Where a model stands. Only <see cref="Available"/> means it can answer now.</summary>
public enum AiModelAvailability
{
    Unavailable,
    Downloadable,
    Downloading,
    Available,
}

/// <summary>The state of a model as the status page shows it.</summary>
/// <param name="Availability">Whether the model can answer.</param>
/// <param name="Summary">Plain-language explanation of the state, written by the model.</param>
/// <param name="Facts">Model and environment facts for the details table.</param>
/// <param name="Steps">The activation checklist, already resolved by <see cref="ActivationChecklist"/>.</param>
/// <param name="Errors">Problems the model reported while probing.</param>
public sealed record AiModelStatus(
    AiModelAvailability Availability,
    string Summary,
    IReadOnlyList<AiModelFact> Facts,
    IReadOnlyList<ActivationStep> Steps,
    IReadOnlyList<string> Errors)
{
    public bool Ready => Availability == AiModelAvailability.Available;
}

/// <summary>One labelled row of model or environment information.</summary>
public sealed record AiModelFact(string Label, string Value);

/// <summary>One step of the activation checklist.</summary>
/// <param name="Id">Stable identifier, unique within a model.</param>
/// <param name="Title">What to do, in a few words.</param>
/// <param name="Detail">How to do it, including the browser page or setting involved.</param>
/// <param name="Completed">True when the step is done.</param>
public sealed record ActivationStep(string Id, string Title, string Detail, bool Completed);

/// <summary>The outcome of a test prompt.</summary>
public sealed record AiModelTest(bool Ok, string? Reply, double Milliseconds, string? Error);

/// <summary>
/// The one rule for the activation checklist, shared by every model: once the model is available, every step
/// is complete. Before that, each model reports which of its steps are done.
/// </summary>
public static class ActivationChecklist
{
    public static IReadOnlyList<ActivationStep> Resolve(IEnumerable<ActivationStep> steps, bool modelReady) =>
        steps.Select(step => modelReady ? step with { Completed = true } : step).ToList();
}
