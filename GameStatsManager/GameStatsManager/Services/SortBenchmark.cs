using System.Diagnostics;
using GameStatsManager.Interfaces;
using GameStatsManager.Models;

namespace GameStatsManager.Services;

/// <summary>Times each sorting strategy on the real player data.</summary>
public static class SortBenchmark
{
    public record Result(string Name, double Milliseconds, bool MatchesBuiltIn);

    /// <summary>
    /// Real data is usually tiny, so the real list is repeated <paramref name="repeat"/> times
    /// to get measurable timings. Order correctness is checked against the built-in sort.
    /// </summary>
    public static List<Result> Run(IReadOnlyList<Player> players, IComparer<Player> comparer,
                                   IEnumerable<ISortStrategy> strategies, int repeat)
    {
        var data = new List<Player>();
        for (int i = 0; i < repeat; i++) data.AddRange(players);

        var reference = new Algorithms.BuiltInSortStrategy().Sort(data, comparer);
        var results = new List<Result>();
        foreach (var s in strategies)
        {
            var sw = Stopwatch.StartNew();
            var sorted = s.Sort(data, comparer);
            sw.Stop();
            bool same = sorted.Count == reference.Count &&
                        sorted.Zip(reference).All(t => comparer.Compare(t.First, t.Second) == 0);
            results.Add(new Result(s.Name, sw.Elapsed.TotalMilliseconds, same));
        }
        return results;
    }
}
