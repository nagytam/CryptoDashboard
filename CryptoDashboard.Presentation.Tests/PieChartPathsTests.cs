using CryptoDashboard.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class PieChartPathsTests
{
    [TestMethod]
    public void Slices_AHalfShare_IsAPathOfTheLeftHalfFromTwelveToSix()
    {
        // The first slice starts at twelve o'clock (50, 0) and runs clockwise to six o'clock (50, 100).
        var paths = PieChartPaths.Slices([0.5m]);

        Assert.AreEqual("M 50 50 L 50 0 A 50 50 0 0 1 50 100 Z", paths[0]);
    }

    [TestMethod]
    public void Slices_AShareOverAHalf_UsesTheLargeArcFlag()
    {
        var paths = PieChartPaths.Slices([0.75m]);

        StringAssert.Contains(paths[0], "A 50 50 0 1 1 ");
    }

    [TestMethod]
    public void Slices_FollowOneAnotherClockwise()
    {
        // Two equal halves: the second starts where the first ends, at six o'clock.
        var paths = PieChartPaths.Slices([0.5m, 0.5m]);

        Assert.AreEqual("M 50 50 L 50 0 A 50 50 0 0 1 50 100 Z", paths[0]);
        Assert.AreEqual("M 50 50 L 50 100 A 50 50 0 0 1 50 0 Z", paths[1]);
    }

    [TestMethod]
    public void Slices_AZeroShare_IsAnEmptyPath()
    {
        var paths = PieChartPaths.Slices([0m, 1m]);

        Assert.AreEqual("", paths[0]);
        Assert.AreEqual(2, paths.Count);
    }

    [TestMethod]
    public void Slices_AFullShare_IsAFullCircle()
    {
        var paths = PieChartPaths.Slices([1m]);

        Assert.AreEqual("M 50 0 A 50 50 0 1 1 50 100 A 50 50 0 1 1 50 0 Z", paths[0]);
    }

    [TestMethod]
    public void Slices_NoShares_IsEmpty()
    {
        Assert.AreEqual(0, PieChartPaths.Slices([]).Count);
    }
}
