namespace GameStatsManager.Models;

/// <summary>One player's statistics for one game.</summary>
public class GameRecord
{
    public int GameId { get; set; }
    public double HoursPlayed { get; set; }
    public int HighScore { get; set; }
    public DateTime LastPlayed { get; set; } = DateTime.Now;

    /// <summary>The best score of each of the last 5 days played, oldest first.</summary>
    public List<DailyScore> RecentScores { get; set; } = new();

    public void AddDailyScore(DateTime when, int score)
    {
        var today = RecentScores.FirstOrDefault(d => d.Day == when.Date);
        if (today == null)
            RecentScores.Add(new DailyScore { Day = when.Date, Score = score });
        else if (score > today.Score)
            today.Score = score;

        RecentScores = RecentScores.OrderBy(d => d.Day).TakeLast(5).ToList(); // the oldest day drops off
    }
}

public class DailyScore
{
    public DateTime Day { get; set; }
    public int Score { get; set; }
}