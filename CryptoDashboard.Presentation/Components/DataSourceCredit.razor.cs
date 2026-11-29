using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Components;

public partial class DataSourceCredit
{
    /// <summary>The selected daily price source, or null when none is selected.</summary>
    [Parameter]
    public PriceSource? Source { get; set; }
}
