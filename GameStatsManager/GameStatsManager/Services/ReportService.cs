using System.Globalization;
using System.Text;
using GameStatsManager.Algorithms;
using GameStatsManager.Exceptions;
using GameStatsManager.Interfaces;
using GameStatsManager.Models;

namespace GameStatsManager.Services;

/// <summary>Builds and exports the "most active" and "top players in each game" reports.</summary>
public class ReportService
{
    private readonly PlayerService _players;
    private readonly GameService _games;
    private readonly ISortStrategy _sorter;
    private readonly IAppLogger _logger;

    public ReportService(PlayerService players, GameService games, ISortStrategy sorter, IAppLogger logger)
    {
        _players = players;
        _games = games;
        _sorter = sorter;
        _logger = logger;
    }

    public List<Player> MostActive(int count) =>
        _players.GetSorted(_sorter, PlayerComparers.ByHoursDesc).Take(count).ToList();

    /// <summary>One line of a per-game ranking.</summary>
    public record RankingRow(int Rank, string Player, int Score);

    /// <summary>The ranking of one game: who has the best score in that game.</summary>
    public record GameRanking(Game Game, List<RankingRow> Rows);

    /// <summary>
    /// A separate ranking for every game in the library. Scores from different games are never
    /// added together. Players with the same score share a rank (1, 1, 3).
    /// </summary>
    public List<GameRanking> GetGameRankings(int count)
    {
        var rankings = new List<GameRanking>();
        foreach (var game in _games.GetAll())
        {
            var players = _players.GetAll().Where(p => p.Records.Any(r => r.GameId == game.Id));
            var ranked = _sorter.Sort(players, PlayerComparers.ByScoreInGameDesc(game.Id));
            int ScoreOf(Player p) => p.Records.First(r => r.GameId == game.Id).HighScore;
            // Keep everyone who ties with the last place, so no equal score is cut off.
            var sorted = ranked.Where((p, i) => i < count || ScoreOf(p) == ScoreOf(ranked[count - 1])).ToList();

            var rows = new List<RankingRow>();
            for (int i = 0; i < sorted.Count; i++)
            {
                int score = ScoreOf(sorted[i]);
                int rank = i > 0 && score == rows[i - 1].Score ? rows[i - 1].Rank : i + 1;
                rows.Add(new RankingRow(rank, sorted[i].Username, score));
            }
            rankings.Add(new GameRanking(game, rows));
        }
        return rankings;
    }

    public string BuildReport(int count)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"GAME STUDIO PLAYER REPORT  -  {DateTime.Now:yyyy-MM-dd HH:mm}");
        sb.AppendLine($"Players: {_players.GetAll().Count}   Games: {_games.GetAll().Count}   (sorted with {_sorter.Name})");
        sb.AppendLine();
        sb.AppendLine($"TOP {count} MOST ACTIVE PLAYERS");
        int rank = 1;
        foreach (var p in MostActive(count))
            sb.AppendLine($"{rank++,2}. {p.Username,-20} {PlayTime.Format(p.TotalHours),9}   {p.GetTier(),-9} {p.GetBadge()}");

        sb.AppendLine();
        sb.AppendLine($"TOP {count} PLAYERS IN EACH GAME");
        sb.AppendLine("(Best score in each game. Scores from different games are never added together.)");
        foreach (var ranking in GetGameRankings(count))
        {
            sb.AppendLine();
            sb.AppendLine($"{ranking.Game.Title} - Top Players");
            if (ranking.Rows.Count == 0)
            {
                sb.AppendLine("  (no scores yet)");
                continue;
            }
            int nameWidth = Math.Max("Player".Length, ranking.Rows.Max(r => r.Player.Length)) + 3;
            sb.AppendLine($"{"Rank",-6}{"Player".PadRight(nameWidth)}{"Best score",10}");
            foreach (var row in ranking.Rows)
                sb.AppendLine($"{row.Rank,-6}{row.Player.PadRight(nameWidth)}{row.Score.ToString("N0", CultureInfo.InvariantCulture),10}");
        }
        return sb.ToString();
    }

    /// <summary>
    /// Game history: for each player, the best score in every game separately,
    /// then the total hours and the overall best score with the game it came from.
    /// </summary>
    public string BuildGameHistory(IEnumerable<Player> players)
    {
        const string header = "========== PLAYER GAME HISTORY ==========";
        var sb = new StringBuilder();
        sb.AppendLine(header);

        foreach (var player in players)
        {
            sb.AppendLine();
            sb.AppendLine($"Player: {player.Username} ({player.GetTier()})   Badge: {player.GetBadge()}");
            sb.AppendLine();

            if (player.Records.Count == 0)
            {
                sb.AppendLine("(no games played yet)");
                continue;
            }

            var titles = _games.GetTitlesFor(player);
            int titleWidth = titles.Max(t => t.Length);
            for (int i = 0; i < player.Records.Count; i++)
            {
                var r = player.Records[i];
                sb.AppendLine($"{titles[i].PadRight(titleWidth)} - Best score: " +
                              $"{r.HighScore.ToString("N0", CultureInfo.InvariantCulture)}   ({PlayTime.Format(r.HoursPlayed)} played)");
                if (r.RecentScores.Count > 0)
                    sb.AppendLine("    Last 5 days: " + string.Join(" | ", r.RecentScores.Select(d =>
                        $"{d.Day.ToString("dd MMM", CultureInfo.InvariantCulture)}: {d.Score.ToString("N0", CultureInfo.InvariantCulture)}")));
            }
            sb.AppendLine();
            sb.AppendLine($"Total hours: {PlayTime.Format(player.TotalHours)}");
            sb.AppendLine($"Overall best score: {_games.DescribeBestScore(player)}");
        }
        return sb.ToString();
    }

    /// <summary>Builds the report and saves it as a time-stamped .txt file. Returns the file path.</summary>
    public string ExportToTxt(string folder, int count = 5) => SaveReportText(folder, BuildReport(count));

    /// <summary>
    /// Saves already-built report text as a time-stamped .txt file inside the folder
    /// (created if needed) and returns the full path. The menu uses this so the text shown on
    /// screen and the text in the file are exactly the same.
    /// </summary>
    public string SaveReportText(string folder, string reportText)
    {
        try
        {
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, $"player_report_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
            File.WriteAllText(path, reportText);
            _logger.Info($"Report exported to {path}.");
            return path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.Error("Report export failed", ex);
            throw new PersistenceException(
                $"Could not save the report: {ex.Message} Check that the folder can be written to.", ex);
        }
    }
}