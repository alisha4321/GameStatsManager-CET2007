namespace GameStatsManager.Models;

/// <summary>One player's statistics for one game.</summary>
public class GameRecord
{
    public int GameId { get; set; }
    public double HoursPlayed { get; set; }
    public int HighScore { get; set; }
    public DateTime LastPlayed { get; set; } = DateTime.Now;
}
