using GameStatsManager.Models;
using Xunit;

namespace GameStatsManager.Tests;

public class BadgeLevelsTests
{
    [Theory]
    [InlineData(0, 0, "Rookie")]
    [InlineData(5, 500, "Rookie")]
    [InlineData(9, 1000, "Rookie")]       // score is enough, hours are not
    [InlineData(10, 900, "Rookie")]       // hours are enough, score is not
    [InlineData(10, 1000, "Silver")]      // both met exactly
    [InlineData(29.9, 9000, "Silver")]    // Gold needs 30 hours
    [InlineData(30, 7999, "Silver")]      // Gold needs 8,000 score
    [InlineData(30, 8000, "Gold")]
    [InlineData(59, 15000, "Gold")]       // Elite needs 60 hours
    [InlineData(100, 14999, "Gold")]      // Elite needs 15,000 score
    [InlineData(60, 15000, "Elite")]
    [InlineData(500, 999999, "Elite")]
    [InlineData(1000, 0, "Rookie")]       // lots of hours but no score
    [InlineData(0, 999999, "Rookie")]     // lots of score but no hours
    public void For_NeedsBothHoursAndScore(double hours, int score, string expected)
    {
        Assert.Equal(expected, BadgeLevels.For(hours, score).Name);
    }

    [Fact]
    public void For_NineHoursFiftyNineMinutes_IsStillRookie_ButTenHoursIsSilver()
    {
        Assert.Equal("Rookie", BadgeLevels.For(9 + 59 / 60.0, 5000).Name);
        Assert.Equal("Silver", BadgeLevels.For(9 + 59 / 60.0 + 1 / 60.0, 5000).Name);
    }

    [Fact]
    public void For_SixTenMinuteSessions_AddUpToOneHourWithoutRoundingErrors()
    {
        double hours = 0;
        for (int i = 0; i < 60; i++) hours += 10 / 60.0; // 60 sessions of 10 minutes = 10 hours

        Assert.Equal("Silver", BadgeLevels.For(hours, 1000).Name);
    }

    [Fact]
    public void Next_WalksUpTheLevels_AndEndsAtElite()
    {
        Assert.Equal("Silver", BadgeLevels.Next(BadgeLevels.All[0])!.Name);
        Assert.Equal("Gold", BadgeLevels.Next(BadgeLevels.All[1])!.Name);
        Assert.Equal("Elite", BadgeLevels.Next(BadgeLevels.All[2])!.Name);
        Assert.Null(BadgeLevels.Next(BadgeLevels.All[3]));
    }

    [Fact]
    public void NextLevelHint_ShowsWhatIsMissing_ForBothParts()
    {
        // 23 minutes and 555 score -> Rookie, needs 9h 37m and 445 more score for Silver.
        Assert.Equal("To reach Silver: 9h 37m more play time and 445 more score.",
                     BadgeLevels.NextLevelHint(23 / 60.0, 555));
    }

    [Fact]
    public void NextLevelHint_MentionsOnlyThePartThatIsStillMissing()
    {
        Assert.Equal("To reach Silver: 100 more score.", BadgeLevels.NextLevelHint(12, 900));
        Assert.Equal("To reach Silver: 2h more play time.", BadgeLevels.NextLevelHint(8, 5000));
    }

    [Fact]
    public void NextLevelHint_AtTheTopLevel_SaysSo()
    {
        Assert.Equal("Highest badge level reached.", BadgeLevels.NextLevelHint(70, 20000));
    }

    [Fact]
    public void LegendText_ListsAllFourLevelsWithTheirRequirements()
    {
        string legend = BadgeLevels.LegendText();

        Assert.Contains("========== PLAYER BADGE LEVELS ==========", legend);
        Assert.Contains("Rookie   : Starting level", legend);
        Assert.Contains("Silver   : 10+ hours and 1,000+ score", legend);
        Assert.Contains("Gold     : 30+ hours and 8,000+ score", legend);
        Assert.Contains("Elite    : 60+ hours and 15,000+ score", legend);
        Assert.Contains("BOTH the hours and the score", legend);
        Assert.Contains("score is the best score in any one game", legend);
    }

    [Fact]
    public void LegendText_HeaderAndFooterLinesAreTheSameWidth()
    {
        var lines = BadgeLevels.LegendText().Split('\n', StringSplitOptions.RemoveEmptyEntries)
                               .Select(l => l.TrimEnd('\r')).ToList();

        Assert.Equal(lines.First().Length, lines.Last().Length);
        Assert.True(lines.Last().All(c => c == '='));
    }
}
