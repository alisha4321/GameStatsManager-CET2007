using System.Text.Json.Serialization;

namespace GameStatsManager.Models;

/// <summary>
/// Abstract player. Subclasses override <see cref="GetTier"/> (polymorphism); the badge is the same
/// for every tier and comes from <see cref="BadgeLevels"/>.
/// JSON keeps the concrete type through a "$type" discriminator.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(StandardPlayer), "standard")]
[JsonDerivedType(typeof(PremiumPlayer), "premium")]
public abstract class Player : BaseEntity
{
    public string Username { get; set; } = "";
    public DateTime JoinedOn { get; set; } = DateTime.Now;
    public List<GameRecord> Records { get; set; } = new();

    [JsonIgnore] public double TotalHours => Records.Sum(r => r.HoursPlayed);
    /// <summary>The player's overall best score: the highest score in any one game.</summary>
    [JsonIgnore] public int BestScore => Records.Count == 0 ? 0 : Records.Max(r => r.HighScore);

    /// <summary>
    /// The game record that the overall best score came from (null when there are no records).
    /// If two games have the same best score, the one the player started first is used.
    /// </summary>
    [JsonIgnore] public GameRecord? BestScoreRecord => Records.Count == 0 ? null : Records.First(r => r.HighScore == BestScore);

    public abstract string GetTier();

    /// <summary>An extra line for the player details screen, or null when the tier has none.</summary>
    public virtual string? GetExtraInsight() => null;

    /// <summary>Rookie, Silver, Gold or Elite, from total hours played and the overall best score.</summary>
    public string GetBadge() => BadgeLevels.For(TotalHours, BestScore).Name;

    public override string ToString() => $"#{Id} {Username} ({GetTier()})";
}

public class StandardPlayer : Player
{
    public override string GetTier() => "Standard";
}

public class PremiumPlayer : Player
{
    public override string GetTier() => "Premium";

    /// <summary>Premium players also see their average play time per game.</summary>
    public override string? GetExtraInsight() =>
        Records.Count == 0 ? null : $"Premium insight: average {PlayTime.Format(TotalHours / Records.Count)} per game.";
}
