using GameStatsManager.Interfaces;
using GameStatsManager.Models;

namespace GameStatsManager.Algorithms;

/// <summary>Ready-made comparers used by the menu and reports.</summary>
public static class PlayerComparers
{
    public static IComparer<Player> ById { get; } = Comparer<Player>.Create((a, b) => a.Id.CompareTo(b.Id));
    public static IComparer<Player> ByUsername { get; } =
        Comparer<Player>.Create((a, b) => string.Compare(a.Username, b.Username, StringComparison.OrdinalIgnoreCase));
    public static IComparer<Player> ByHoursDesc { get; } = Comparer<Player>.Create((a, b) => b.TotalHours.CompareTo(a.TotalHours));
    /// <summary>Highest best-score first, looking only at one game (players without that game count as 0).</summary>
    public static IComparer<Player> ByScoreInGameDesc(int gameId) => Comparer<Player>.Create((a, b) =>
        ScoreInGame(b, gameId).CompareTo(ScoreInGame(a, gameId)));

    private static int ScoreInGame(Player p, int gameId) => p.Records.FirstOrDefault(r => r.GameId == gameId)?.HighScore ?? 0;

    public static IComparer<Player> ByScoreDesc { get; } = Comparer<Player>.Create((a, b) => b.BestScore.CompareTo(a.BestScore));
}

/// <summary>Manual bubble sort with early exit. O(n^2), stable.</summary>
public class BubbleSortStrategy : ISortStrategy
{
    public string Name => "Bubble Sort (manual)";

    public List<Player> Sort(IEnumerable<Player> source, IComparer<Player> comparer)
    {
        var list = source.ToList();
        for (int pass = 0; pass < list.Count - 1; pass++)
        {
            bool swapped = false;
            for (int i = 0; i < list.Count - 1 - pass; i++)
            {
                if (comparer.Compare(list[i], list[i + 1]) > 0)
                {
                    (list[i], list[i + 1]) = (list[i + 1], list[i]);
                    swapped = true;
                }
            }
            if (!swapped) break;
        }
        return list;
    }
}

/// <summary>Built-in LINQ OrderBy (stable) for comparison with the manual versions.</summary>
public class BuiltInSortStrategy : ISortStrategy
{
    public string Name => "Built-in (LINQ OrderBy)";

    public List<Player> Sort(IEnumerable<Player> source, IComparer<Player> comparer) =>
        source.OrderBy(p => p, comparer).ToList();
}
