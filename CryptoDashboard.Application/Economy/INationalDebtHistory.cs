using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Application.Economy;

/// <summary>Port: where the national debt history comes from. The infrastructure layer decides how it is stored.</summary>
public interface INationalDebtHistory
{
    /// <summary>The total public debt of the US federal government, or null when no data is available.</summary>
    NationalDebtHistory? UsTotalDebt { get; }
}
