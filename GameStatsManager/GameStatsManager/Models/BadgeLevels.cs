using System.Globalization;
using System.Text;

namespace GameStatsManager.Models;

/// <summary>One badge level and what a player needs for it. A player needs BOTH the hours and the score.</summary>
public record BadgeLevel(string Name, double MinHours, int MinScore);

/// <summary>
/// The four badge levels (same for every player, whatever their tier) and the rules for earning them.
/// Hours = total time played across all games. Score = the overall best score (the highest score in any one game).
/// To change a requirement, change the numbers in <see cref="All"/>.
/// </summary>
public static class BadgeLevels
{
    public static readonly IReadOnlyList<BadgeLevel> All = new[]
    {
        new BadgeLevel("Rookie", 0, 0),        // starting level
        new BadgeLevel("Silver", 10, 1000),
        new BadgeLevel("Gold", 30, 8000),
        new BadgeLevel("Elite", 60, 15000),
    };

    /// <summary>The highest level whose hours AND score requirements are both met.</summary>
    public static BadgeLevel For(double hours, int score)
    {
        var current = All[0];
        foreach (var level in All)
            if (HoursMet(hours, level) && score >= level.MinScore) current = level;
        return current;
    }

    /// <summary>The level after the given one, or null when it is already the top level.</summary>
    public static BadgeLevel? Next(BadgeLevel current)
    {
        int index = All.ToList().FindIndex(l => l.Name == current.Name);
        return index >= 0 && index + 1 < All.Count ? All[index + 1] : null;
    }

    /// <summary>Tells a player what is still missing for the next level.</summary>
    public static string NextLevelHint(double hours, int score)
    {
        var next = Next(For(hours, score));
        if (next == null) return "Highest badge level reached.";

        var missing = new List<string>();
        if (!HoursMet(hours, next))
            missing.Add($"{PlayTime.Format(next.MinHours - Math.Round(hours * 60) / 60.0)} more play time");
        if (score < next.MinScore)
            missing.Add($"{(next.MinScore - score).ToString("N0", CultureInfo.InvariantCulture)} more score");
        return $"To reach {next.Name}: {string.Join(" and ", missing)}.";
    }

    /// <summary>The "PLAYER BADGE LEVELS" box shown under the players table. Built from <see cref="All"/>.</summary>
    public static string LegendText()
    {
        const string header = "========== PLAYER BADGE LEVELS ==========";
        var sb = new StringBuilder();
        sb.AppendLine(header);
        sb.AppendLine();
        foreach (var level in All)
        {
            string need = level.MinHours == 0 && level.MinScore == 0
                ? "Starting level"
                : $"{level.MinHours.ToString("0.##", CultureInfo.InvariantCulture)}+ hours and " +
                  $"{level.MinScore.ToString("N0", CultureInfo.InvariantCulture)}+ score";
            sb.AppendLine($"{level.Name,-9}: {need}");
        }
        sb.AppendLine();
        sb.AppendLine("A player needs BOTH the hours and the score for a level.");
        sb.AppendLine("Hours are the total across all games; score is the best score in any one game.");
        sb.AppendLine(new string('=', header.Length));
        return sb.ToString();
    }

    // Compared in whole minutes, the same way play time is shown, so 9h 59m never counts as 10h.
    private static bool HoursMet(double hours, BadgeLevel level) =>
        Math.Round(hours * 60, MidpointRounding.AwayFromZero) >= level.MinHours * 60;
}
