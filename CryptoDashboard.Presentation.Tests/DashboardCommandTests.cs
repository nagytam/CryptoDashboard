using CryptoDashboard.Commands;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class DashboardCoinsTests
{
    [TestMethod]
    public void StartsWithBitcoinEthereumAndSolana()
    {
        var dashboard = new DashboardCoins();

        CollectionAssert.AreEqual(new[] { "BTCUSDT", "ETHUSDT", "SOLUSDT" }, dashboard.Symbols.ToArray());
    }

    [TestMethod]
    public void Add_AppendsTheCoinOnlyOnce()
    {
        var dashboard = new DashboardCoins();

        dashboard.Add("ADAUSDT");
        dashboard.Add("adausdt");

        CollectionAssert.AreEqual(new[] { "BTCUSDT", "ETHUSDT", "SOLUSDT", "ADAUSDT" }, dashboard.Symbols.ToArray());
    }

    [TestMethod]
    public void Remove_DropsTheCoin()
    {
        var dashboard = new DashboardCoins();

        dashboard.Remove("ETHUSDT");

        Assert.IsFalse(dashboard.Contains("ETHUSDT"));
        CollectionAssert.AreEqual(new[] { "BTCUSDT", "SOLUSDT" }, dashboard.Symbols.ToArray());
    }

    [TestMethod]
    public void Remove_OfACoinThatIsNotShown_ChangesNothing()
    {
        var dashboard = new DashboardCoins();

        dashboard.Remove("DOGEUSDT");

        Assert.AreEqual(3, dashboard.Symbols.Count);
    }
}

[TestClass]
public class AddCoinCommandTests
{
    private static CoinHistory Ada() => new("ADAUSDT", "Cardano", []);

    [TestMethod]
    public void Label_Hint_AndIcon_DescribeTheCoin()
    {
        ICommand command = new AddCoinCommand(new DashboardCoins(), Ada());

        Assert.AreEqual("Add ADA", command.Label);
        Assert.AreEqual("Add Cardano (ADA) to the dashboard", command.Hint);
        Assert.AreEqual("e-icons e-plus", command.Icon);
    }

    [TestMethod]
    public void IsEnabled_OnlyForACoinThatIsNotShown()
    {
        var dashboard = new DashboardCoins();

        ICommand missing = new AddCoinCommand(dashboard, Ada());
        ICommand shown = new AddCoinCommand(dashboard, new CoinHistory("BTCUSDT", "Bitcoin", []));

        Assert.IsTrue(missing.IsEnabled);
        Assert.IsFalse(missing.IsDisabled);
        Assert.IsFalse(shown.IsEnabled);
        Assert.IsTrue(shown.IsDisabled);
    }

    [TestMethod]
    public async Task OnExecuteAsync_ShowsTheCoin()
    {
        var dashboard = new DashboardCoins();
        ICommand command = new AddCoinCommand(dashboard, Ada());

        await command.OnExecuteAsync();

        Assert.IsTrue(dashboard.Contains("ADAUSDT"));
        Assert.IsTrue(command.IsDisabled);
    }

    [TestMethod]
    public async Task OnExecuteAsync_WhileDisabled_ChangesNothing()
    {
        var dashboard = new DashboardCoins();
        dashboard.Add("ADAUSDT");
        ICommand command = new AddCoinCommand(dashboard, Ada());

        await command.OnExecuteAsync();

        Assert.AreEqual(4, dashboard.Symbols.Count);
    }
}

[TestClass]
public class RemoveCoinCommandTests
{
    private static CoinHistory Ethereum() => new("ETHUSDT", "Ethereum", []);

    [TestMethod]
    public void Label_Hint_AndIcon_DescribeTheCoin()
    {
        ICommand command = new RemoveCoinCommand(new DashboardCoins(), Ethereum());

        Assert.AreEqual("Remove", command.Label);
        Assert.AreEqual("Remove Ethereum (ETH) from the dashboard", command.Hint);
        Assert.AreEqual("e-icons e-minus", command.Icon);
    }

    [TestMethod]
    public void IsEnabled_OnlyForACoinThatIsShown()
    {
        var dashboard = new DashboardCoins();

        ICommand shown = new RemoveCoinCommand(dashboard, Ethereum());
        ICommand missing = new RemoveCoinCommand(dashboard, new CoinHistory("DOGEUSDT", "Dogecoin", []));

        Assert.IsTrue(shown.IsEnabled);
        Assert.IsFalse(shown.IsDisabled);
        Assert.IsFalse(missing.IsEnabled);
        Assert.IsTrue(missing.IsDisabled);
    }

    [TestMethod]
    public async Task OnExecuteAsync_HidesTheCoin()
    {
        var dashboard = new DashboardCoins();
        ICommand command = new RemoveCoinCommand(dashboard, Ethereum());

        await command.OnExecuteAsync();

        Assert.IsFalse(dashboard.Contains("ETHUSDT"));
        Assert.IsTrue(command.IsDisabled);
    }

    [TestMethod]
    public async Task OnExecuteAsync_WhileDisabled_ChangesNothing()
    {
        var dashboard = new DashboardCoins();
        ICommand command = new RemoveCoinCommand(dashboard, new CoinHistory("DOGEUSDT", "Dogecoin", []));

        await command.OnExecuteAsync();

        CollectionAssert.AreEqual(new[] { "BTCUSDT", "ETHUSDT", "SOLUSDT" }, dashboard.Symbols.ToArray());
    }

    [TestMethod]
    public async Task AddThenRemove_RoundTripsTheCoin()
    {
        var dashboard = new DashboardCoins();
        var ada = Ada();

        await new AddCoinCommand(dashboard, ada).OnExecuteAsync();
        await new RemoveCoinCommand(dashboard, ada).OnExecuteAsync();

        CollectionAssert.AreEqual(new[] { "BTCUSDT", "ETHUSDT", "SOLUSDT" }, dashboard.Symbols.ToArray());
    }

    private static CoinHistory Ada() => new("ADAUSDT", "Cardano", []);
}
