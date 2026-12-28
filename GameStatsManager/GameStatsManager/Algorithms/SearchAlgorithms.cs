using GameStatsManager.Models;

namespace GameStatsManager.Algorithms;

public static class SearchAlgorithms
{
    /// <summary>Linear search (case-insensitive exact username match). O(n).</summary>
    public static Player? LinearSearchByUsername(IReadOnlyList<Player> players, string username)
    {
        for (int i = 0; i < players.Count; i++)
            if (string.Equals(players[i].Username, username, StringComparison.OrdinalIgnoreCase))
                return players[i];
        return null;
    }

    /// <summary>Linear search returning every username containing the text. O(n).</summary>
    public static List<Player> LinearSearchContains(IReadOnlyList<Player> players, string text)
    {
        var result = new List<Player>();
        foreach (var p in players)
            if (p.Username.Contains(text, StringComparison.OrdinalIgnoreCase))
                result.Add(p);
        return result;
    }

    /// <summary>Binary search by Id. The list MUST be sorted ascending by Id. O(log n).</summary>
    public static T? BinarySearchById<T>(IReadOnlyList<T> sortedById, int id) where T : BaseEntity
    {
        int low = 0, high = sortedById.Count - 1;
        while (low <= high)
        {
            int mid = low + (high - low) / 2;
            int midId = sortedById[mid].Id;
            if (midId == id) return sortedById[mid];
            if (midId < id) low = mid + 1; else high = mid - 1;
        }
        return null;
    }
}
