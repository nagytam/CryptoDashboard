using CryptoDashboard.Domain.Security;

namespace CryptoDashboard.Application.Security;

/// <summary>Port: the known hacks and exploits, newest first. The infrastructure layer decides where they come from.</summary>
public interface ISecurityIncidents
{
    IReadOnlyList<SecurityIncident> All { get; }
}
