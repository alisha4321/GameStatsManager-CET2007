namespace GameStatsManager.Models;

/// <summary>Common base for every stored record (gives each a unique integer Id).</summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
}
