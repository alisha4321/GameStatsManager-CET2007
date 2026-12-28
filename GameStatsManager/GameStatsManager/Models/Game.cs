namespace GameStatsManager.Models;

/// <summary>A game in the studio's library.</summary>
public class Game : BaseEntity
{
    public string Title { get; set; } = "";
    public string Genre { get; set; } = "";
}
