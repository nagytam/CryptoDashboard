using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Application.Economy;

/// <summary>Port: the dates of the central bank rate decisions. The infrastructure layer decides where they are kept.</summary>
public interface IRateDecisionCalendar
{
    /// <summary>Every announced rate decision of the listed central banks, in ascending date order.</summary>
    IReadOnlyList<RateDecision> Decisions { get; }
}
