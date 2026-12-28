using GameStatsManager.Models;

namespace GameStatsManager.Interfaces;

/// <summary>Strategy pattern: interchangeable sorting algorithms.</summary>
public interface ISortStrategy
{
    string Name { get; }
    List<Player> Sort(IEnumerable<Player> source, IComparer<Player> comparer);
}
