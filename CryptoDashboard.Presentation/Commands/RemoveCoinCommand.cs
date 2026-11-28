using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Services;

namespace CryptoDashboard.Commands;

/// <summary>Hides a coin from the dashboard. Disabled when the coin is not shown.</summary>
public sealed class RemoveCoinCommand(DashboardCoins dashboard, CoinHistory coin) : ICommand
{
    public string Label => "Remove";

    public string Hint => $"Remove {coin.Name} ({coin.CoinSymbol}) from the dashboard";

    public string Icon => "e-icons e-minus";

    public bool IsEnabled => dashboard.Contains(coin.Symbol);

    public Task OnExecuteAsync()
    {
        if (!IsEnabled)
        {
            return Task.CompletedTask;
        }

        dashboard.Remove(coin.Symbol);
        return Task.CompletedTask;
    }
}
