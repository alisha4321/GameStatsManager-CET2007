using GameStatsManager.Models;
using Xunit;

namespace GameStatsManager.Tests;

public class RecentScoresTests
{
    [Fact]
    public void AddDailyScore_KeepsOnlyTheLastFiveDays()
    {
        var record = new GameRecord();

        for (int day = 1; day <= 6; day++)
            record.AddDailyScore(new DateTime(2026, 12, day), day * 100);

        Assert.Equal(new[] { 200, 300, 400, 500, 600 }, record.RecentScores.Select(d => d.Score));
    }

    [Fact]
    public void AddDailyScore_SameDay_KeepsTheBetterScore()
    {
        var record = new GameRecord();

        record.AddDailyScore(new DateTime(2026, 12, 1, 9, 0, 0), 900);
        record.AddDailyScore(new DateTime(2026, 12, 1, 18, 0, 0), 500);

        Assert.Equal(900, record.RecentScores.Single().Score);
    }
}