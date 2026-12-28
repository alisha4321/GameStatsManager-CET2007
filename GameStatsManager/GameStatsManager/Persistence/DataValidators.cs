using GameStatsManager.Models;

namespace GameStatsManager.Persistence;

/// <summary>
/// Checks records read from a JSON file. A record that fails is skipped (and logged)
/// instead of crashing the program or hiding the other, good records.
/// Each method returns a short problem description, or null when the record is fine.
/// </summary>
public static class DataValidators
{
    public static string? ForPlayer(Player p)
    {
        if (string.IsNullOrWhiteSpace(p.Username)) return "the username is missing";
        if (p.Records == null) return "the stats list is missing";
        foreach (var r in p.Records)
        {
            if (r == null) return "a stats entry is empty";
            if (double.IsNaN(r.HoursPlayed) || r.HoursPlayed < 0) return $"invalid hours for game {r.GameId}";
            if (r.HighScore < 0) return $"negative high score for game {r.GameId}";
        }
        return null;
    }

    public static string? ForGame(Game g)
    {
        if (string.IsNullOrWhiteSpace(g.Title)) return "the game title is missing";
        return null;
    }
}
