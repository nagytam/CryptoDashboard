using CryptoDashboard.Application.Prices;
using CryptoDashboard.Components;
using CryptoDashboard.Localization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class LiveStatusRuleTests
{
    [TestInitialize]
    public void English() => Languages.Apply("en");

    [TestMethod]
    public void FailedAndReconnectingStatesShowTheConnectionProblem()
    {
        Assert.AreEqual(("failed", "connection failed"), LiveStatusRule.Describe(LiveFeedState.Failed, true, true, 0, 30));
        Assert.AreEqual(("connecting", "Reconnecting"), LiveStatusRule.Describe(LiveFeedState.Reconnecting, true, true, 0, 30));
    }

    [TestMethod]
    public void ConnectingShowsConnecting()
    {
        Assert.AreEqual(("connecting", "Connecting"), LiveStatusRule.Describe(LiveFeedState.Connecting, true, false, 0, 30));
    }

    [TestMethod]
    public void NothingSelectedOrStoppedIsIdle()
    {
        Assert.AreEqual(("idle", "Not streaming"), LiveStatusRule.Describe(LiveFeedState.Live, false, true, 0, 30));
        Assert.AreEqual(("idle", "Not streaming"), LiveStatusRule.Describe(LiveFeedState.Stopped, true, true, 0, 30));
    }

    [TestMethod]
    public void LiveWithoutATickYetIsWaitingForTicks()
    {
        Assert.AreEqual(("connecting", "Waiting for ticks"), LiveStatusRule.Describe(LiveFeedState.Live, true, false, 0, 30));
    }

    [TestMethod]
    public void RecentTickIsLive()
    {
        Assert.AreEqual(("live", "live"), LiveStatusRule.Describe(LiveFeedState.Live, true, true, 30, 30));
    }

    [TestMethod]
    public void TickOlderThanTheLimitIsStale()
    {
        Assert.AreEqual(("stale", "Stale"), LiveStatusRule.Describe(LiveFeedState.Live, true, true, 31, 30));
    }
}
