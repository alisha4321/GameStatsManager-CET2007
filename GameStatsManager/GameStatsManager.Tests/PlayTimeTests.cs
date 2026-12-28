using GameStatsManager.Models;
using Xunit;

namespace GameStatsManager.Tests;

public class PlayTimeTests
{
    [Theory]
    [InlineData("2", 2.0)]
    [InlineData("2.5", 2.5)]
    [InlineData("0", 0.0)]
    [InlineData("45 min", 0.75)]
    [InlineData("45min", 0.75)]
    [InlineData("45m", 0.75)]
    [InlineData("90 minutes", 1.5)]
    [InlineData("23 MIN", 23.0 / 60)]
    [InlineData("2h", 2.0)]
    [InlineData("2 hours", 2.0)]
    [InlineData("1h 30m", 1.5)]
    [InlineData("1h30m", 1.5)]
    [InlineData("1 hour 15 minutes", 1.25)]
    [InlineData("  3 hrs  ", 3.0)]
    public void TryParse_AcceptsHoursAndMinutes(string input, double expectedHours)
    {
        Assert.True(PlayTime.TryParse(input, out double hours));
        Assert.True(Math.Abs(hours - expectedHours) < 1e-9);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("24 min extra")]
    [InlineData("-5")]
    [InlineData("-5 min")]
    [InlineData("min")]
    [InlineData("1h 30")]
    [InlineData("2,5")]
    [InlineData("NaN")]
    public void TryParse_RejectsEverythingElse(string input)
    {
        Assert.True(!PlayTime.TryParse(input, out _));
    }

    [Theory]
    [InlineData(0.0, "0 min")]
    [InlineData(0.75, "45 min")]
    [InlineData(0.0166667, "1 min")]
    [InlineData(1.0, "1h")]
    [InlineData(1.5, "1h 30m")]
    [InlineData(2.0833333, "2h 05m")]
    [InlineData(12.0, "12h")]
    [InlineData(100.25, "100h 15m")]
    public void Format_ShowsHoursAndMinutesTheWayPeopleSayThem(double hours, string expected)
    {
        Assert.Equal(expected, PlayTime.Format(hours));
    }

    [Fact]
    public void ParseThenFormat_RoundTripsMinutes()
    {
        Assert.True(PlayTime.TryParse("45 min", out double hours));
        Assert.Equal("45 min", PlayTime.Format(hours));
    }
}
