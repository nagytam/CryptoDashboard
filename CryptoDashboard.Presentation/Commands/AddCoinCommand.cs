using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Services;

namespace CryptoDashboard.Commands;

/// <summary>Shows a coin that is not on the dashboard yet. Disabled when the coin is already shown.</summary>
public sealed class AddCoinCommand(DashboardCoins dashboard, CoinHistory coin) : ICommand
{
    public string Label => $"Add {coin.CoinSymbol}";

    public string Hint => $"Add {coin.Name} ({coin.CoinSymbol}) to the dashboard";

    public string Icon => "e-icons e-plus";

    public bool IsEnabled => !dashboard.Contains(coin.Symbol);

    public Task OnExecuteAsync()
    {
        if (!IsEnabled)
        {
            return Task.CompletedTask;
        }

        dashboard.Add(coin.Symbol);
        return Task.CompletedTask;
    }
}
