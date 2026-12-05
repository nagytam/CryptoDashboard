using CryptoDashboard.Application.Economy;
using CryptoDashboard.Application.Markets;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class MarketCorrelationMatrixTests
{
    private static List<(DateOnly Date, decimal Value)> Changes(params decimal[] values) =>
        values.Select((value, i) => (new DateOnly(2024, 1, 1).AddDays(i), value)).ToList();

    [TestMethod]
    public void Build_IsSymmetricWithOnesOnTheDiagonal()
    {
        var assets = new List<MatrixAsset>
        {
            new("A", "coins", Changes(1, 2, 3, 4, 5)),
            new("B", "stocks", Changes(2, 4, 6, 8, 10)),
            new("C", "commodities", Changes(5, 4, 3, 2, 1)),
        };

        var matrix = MarketCorrelationMatrix.Build(assets, null);

        Assert.AreEqual(3, matrix.Count);
        for (var row = 0; row < 3; row++)
        {
            Assert.AreEqual(1m, matrix[row][row].Coefficient!.Value, 0.000001m);
            for (var column = 0; column < 3; column++)
            {
                Assert.AreEqual(matrix[row][column].Coefficient, matrix[column][row].Coefficient);
            }
        }

        Assert.AreEqual(1m, matrix[0][1].Coefficient!.Value, 0.000001m, "A and B move together");
        Assert.AreEqual(-1m, matrix[0][2].Coefficient!.Value, 0.000001m, "A and C move in opposite directions");
    }

    [TestMethod]
    public void Build_UsesTheDatesBothAssetsShare()
    {
        var first = Changes(1, 2, 3, 4, 5);
        var second = Changes(9, 9, 2, 4, 6, 8);
        var assets = new List<MatrixAsset> { new("A", "coins", first), new("B", "stocks", second) };

        var matrix = MarketCorrelationMatrix.Build(assets, null);

        Assert.AreEqual(CorrelationStatistics.Between(first, second).Observations, matrix[0][1].Observations);
    }

    [TestMethod]
    public void Build_LeavesOutTheDatesBeforeTheStart()
    {
        var assets = new List<MatrixAsset>
        {
            new("A", "coins", Changes(1, 2, 3, 4, 5)),
            new("B", "stocks", Changes(2, 4, 6, 8, 10)),
        };

        var matrix = MarketCorrelationMatrix.Build(assets, new DateOnly(2024, 1, 3));

        Assert.AreEqual(3, matrix[0][1].Observations);
    }

    [TestMethod]
    public void Build_MatchesThePairwiseCorrelationOfEachPair()
    {
        var random = new Random(7);
        var start = new DateOnly(2024, 1, 1);
        var assets = Enumerable.Range(0, 4)
            .Select(i => new MatrixAsset("A" + i, "g", Enumerable.Range(0, 60)
                .Where(_ => random.Next(10) > 1)
                .Select(d => (start.AddDays(d), (decimal)Math.Round(random.NextDouble() - 0.5, 4)))
                .ToList()))
            .ToList();

        var matrix = MarketCorrelationMatrix.Build(assets, null);

        for (var row = 0; row < assets.Count; row++)
        {
            for (var column = 0; column < assets.Count; column++)
            {
                var expected = CorrelationStatistics.Between(assets[row].Changes, assets[column].Changes);
                Assert.AreEqual(expected.Observations, matrix[row][column].Observations);
                if (expected.Coefficient is { } coefficient)
                {
                    Assert.IsTrue(Math.Abs(coefficient - matrix[row][column].Coefficient!.Value) < 0.000001m, $"{row},{column}");
                }
                else
                {
                    Assert.IsNull(matrix[row][column].Coefficient);
                }
            }
        }
    }
}
