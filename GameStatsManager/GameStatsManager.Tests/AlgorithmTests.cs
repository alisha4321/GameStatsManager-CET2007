using GameStatsManager.Algorithms;
using GameStatsManager.Interfaces;
using GameStatsManager.Models;
using GameStatsManager.Services;
using Xunit;

namespace GameStatsManager.Tests;

public class AlgorithmTests
{
    private static List<Player> Sample() => new()
    {
        TestData.MakePlayer(1, "Delta", 10, 500),
        TestData.MakePlayer(2, "alpha", 90, 100),
        TestData.MakePlayer(3, "Charlie", 45, 900),
        TestData.MakePlayer(4, "Bravo", 45, 300),
    };

    [Fact]
    public void BinarySearchById_FindsExistingAndMissingIds()
    {
        var list = Sample();

        Assert.Equal("Charlie", SearchAlgorithms.BinarySearchById(list, 3)!.Username);
        Assert.Equal("Delta", SearchAlgorithms.BinarySearchById(list, 1)!.Username);   // first
        Assert.Equal("Bravo", SearchAlgorithms.BinarySearchById(list, 4)!.Username);   // last
        Assert.Null(SearchAlgorithms.BinarySearchById(list, 99));
        Assert.Null(SearchAlgorithms.BinarySearchById(new List<Player>(), 1));
    }

    [Fact]
    public void LinearSearch_IsCaseInsensitive_AndSupportsPartialMatch()
    {
        var list = Sample();

        Assert.Equal(2, SearchAlgorithms.LinearSearchByUsername(list, "ALPHA")!.Id);
        Assert.Null(SearchAlgorithms.LinearSearchByUsername(list, "zulu"));
        // "l" appears in Delta, alpha and Charlie (not Bravo).
        Assert.Equal(3, SearchAlgorithms.LinearSearchContains(list, "l").Count);
    }

    public static IEnumerable<object[]> Strategies() => new[]
    {
        new object[] { new BubbleSortStrategy() },
        new object[] { new BuiltInSortStrategy() },
    };

    [Theory]
    [MemberData(nameof(Strategies))]
    public void SortStrategies_OrderByHoursDescending(ISortStrategy strategy)
    {
        var sorted = strategy.Sort(Sample(), PlayerComparers.ByHoursDesc);

        Assert.Equal(new[] { 90.0, 45.0, 45.0, 10.0 }, sorted.Select(p => p.TotalHours));
    }

    [Theory]
    [MemberData(nameof(Strategies))]
    public void SortStrategies_AreStable_ForEqualKeys(ISortStrategy strategy)
    {
        // Charlie (id 3) and Bravo (id 4) both have 45 hours: original order must be kept.
        var sorted = strategy.Sort(Sample(), PlayerComparers.ByHoursDesc);

        Assert.Equal(new[] { "alpha", "Charlie", "Bravo", "Delta" }, sorted.Select(p => p.Username));
    }

    [Theory]
    [MemberData(nameof(Strategies))]
    public void SortStrategies_HandleEmptyAndSingleItemLists(ISortStrategy strategy)
    {
        Assert.Empty(strategy.Sort(new List<Player>(), PlayerComparers.ById));
        Assert.Single(strategy.Sort(new[] { TestData.MakePlayer(1, "Solo", 1, 1) }, PlayerComparers.ById));
    }

    [Fact]
    public void SortStrategies_DoNotModifyTheOriginalList()
    {
        var original = Sample();
        new BubbleSortStrategy().Sort(original, PlayerComparers.ByUsername);

        Assert.Equal(new[] { 1, 2, 3, 4 }, original.Select(p => p.Id));
    }

    [Fact]
    public void Benchmark_AllStrategiesMatchBuiltInOrder()
    {
        var results = SortBenchmark.Run(Sample(), PlayerComparers.ByScoreDesc,
            new ISortStrategy[] { new BubbleSortStrategy() }, repeat: 20);

        Assert.All(results, r => Assert.True(r.MatchesBuiltIn));
    }

    [Fact]
    public void ByScoreInGameDesc_ComparesOnlyTheChosenGame()
    {
        var a = new StandardPlayer { Id = 1, Username = "Aaaa" };
        a.Records.Add(new GameRecord { GameId = 1, HighScore = 900 });
        a.Records.Add(new GameRecord { GameId = 2, HighScore = 50 });
        var b = new StandardPlayer { Id = 2, Username = "Bbbb" };
        b.Records.Add(new GameRecord { GameId = 1, HighScore = 100 });
        b.Records.Add(new GameRecord { GameId = 2, HighScore = 800 });

        var game1 = new BuiltInSortStrategy().Sort(new Player[] { a, b }, PlayerComparers.ByScoreInGameDesc(1));
        var game2 = new BuiltInSortStrategy().Sort(new Player[] { a, b }, PlayerComparers.ByScoreInGameDesc(2));

        Assert.Equal(new[] { "Aaaa", "Bbbb" }, game1.Select(p => p.Username));
        Assert.Equal(new[] { "Bbbb", "Aaaa" }, game2.Select(p => p.Username));
    }
}
