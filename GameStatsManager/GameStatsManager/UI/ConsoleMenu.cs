using GameStatsManager.Algorithms;
using GameStatsManager.Exceptions;
using GameStatsManager.Interfaces;
using GameStatsManager.Models;
using GameStatsManager.Services;

namespace GameStatsManager.UI;

/// <summary>All console interaction lives here so Program.cs stays minimal.</summary>
public class ConsoleMenu
{
    private const int MenuMax = 17;

    // Menu colours (change them here). Only the headings are coloured; the title keeps its own colour.
    private const ConsoleColor TitleColor = ConsoleColor.Cyan;
    private const string MenuTitle = "===== GAME LIBRARY & PLAYER STATS MANAGER =====";
    private const ConsoleColor HeadingColor = ConsoleColor.Red;
    private const ConsoleColor DividerColor = ConsoleColor.Yellow;

    // Line printed between the result of an action and the next menu.
    private static readonly string Divider = new('-', 60);

    private readonly PlayerService _players;
    private readonly GameService _games;
    private readonly ReportService _reports;
    private readonly IAppLogger _logger;
    private readonly string _exportFolder;

    private readonly List<ISortStrategy> _strategies = new()
    {
        new BubbleSortStrategy(), new BuiltInSortStrategy()
    };

    public ConsoleMenu(PlayerService players, GameService games, ReportService reports,
                       IAppLogger logger, string exportFolder)
    {
        _players = players;
        _games = games;
        _reports = reports;
        _logger = logger;
        _exportFolder = exportFolder;
    }

    public void Run()
    {
        _logger.Info("Application started.");
        try
        {
            bool running = true;
            while (running)
            {
                ShowMenu();
                string choice;
                try { choice = InputReader.ReadString("Choose an option").ToUpperInvariant(); }
                catch (InputCancelledException) { continue; } // "cancel" at the main prompt does nothing
                running = Dispatch(choice);
                if (running) WriteColored("\n" + Divider, DividerColor); // marks the end of the result
            }
        }
        catch (EndOfStreamException)
        {
            Console.WriteLine("\nInput closed. Exiting.");
        }
        _logger.Info("Application closed.");
    }

    private static void ShowMenu()
    {
        WriteColored("\n" + MenuTitle, TitleColor);

        WriteColored(" PLAYERS                          GAMES", HeadingColor);
        Console.WriteLine("  1  Add player                    5  Add game");
        Console.WriteLine("  2  List players                  6  List games");
        Console.WriteLine("  3  Update player                 7  Update game");
        Console.WriteLine("  4  Delete player                 8  Delete game");

        WriteColored(" STATS                            FIND, SORT, REPORT", HeadingColor);
        Console.WriteLine("  9  Record play session          12  Search player by ID");
        Console.WriteLine(" 10  Update stats (overwrite)     13  Search player by username");
        Console.WriteLine(" 11  Game history                 14  Sort players");
        Console.WriteLine("                                  15  Reports (most active / top players per game)");
        Console.WriteLine("                                  16  Export report to TXT");
        Console.WriteLine("                                  17  Compare sorting algorithms");

        Console.WriteLine("  0  Exit (changes are saved automatically)   Tip: type the word cancel at any prompt to go back");
        WriteColored(new string('=', MenuTitle.Length), TitleColor); // closing line, same colour as the title
    }

    private static void WriteColored(string text, ConsoleColor color)
    {
        var previous = Console.ForegroundColor;
        Console.ForegroundColor = color;
        try { Console.WriteLine(text); }
        finally { Console.ForegroundColor = previous; } // always restore, even if writing fails
    }

    /// <summary>
    /// Asks for a value and checks it straight away. If the check fails, the problem is shown
    /// and the same question is asked again. With allowEmpty, pressing Enter returns "" (keep the old value).
    /// </summary>
    private static string ReadValid(string prompt, Action<string> check, bool allowEmpty = false)
    {
        while (true)
        {
            string value = InputReader.ReadString(prompt, allowEmpty);
            if (value.Length == 0) return value;
            try
            {
                check(value);
                return value;
            }
            catch (GameStatsException ex)
            {
                Console.WriteLine($"  [!] {ex.Message}");
            }
        }
    }

    private bool Dispatch(string choice)
    {
        try
        {
            switch (choice)
            {
                case "1": AddPlayer(); break;
                case "2": ListPlayers(_players.GetAll(), full: true); break;
                case "3": UpdatePlayer(); break;
                case "4": DeletePlayer(); break;
                case "5": AddGame(); break;
                case "6": ListGames(); break;
                case "7": UpdateGame(); break;
                case "8": DeleteGame(); break;
                case "9": RecordSession(); break;
                case "10": OverwriteStats(); break;
                case "11": ShowGameHistory(); break;
                case "12": SearchById(); break;
                case "13": SearchByUsername(); break;
                case "14": SortPlayers(); break;
                case "15": ShowReports(); break;
                case "16": ExportReport(); break;
                case "17": CompareSorts(); break;
                case "0": return false;
                default:
                    Console.WriteLine($"'{choice}' is not a menu option. Enter a number from 0 to {MenuMax}.");
                    break;
            }
        }
        catch (InputCancelledException)
        {
            Console.WriteLine("Cancelled. Nothing was changed.");
        }
        catch (EndOfStreamException) { throw; }
        catch (GameStatsException ex)
        {
            Console.WriteLine($"\n[!] {ex.Message}");
            _logger.Warn($"Rejected action: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine("\n[!] Something unexpected went wrong. The details were written to the log file.");
            _logger.Error("Unexpected error", ex);
        }
        return true;
    }

    // ---------- players ----------

    private void AddPlayer()
    {
        string name = ReadValid("Username (4-20 letters, digits or _)", n => _players.CheckUsername(n));
        string tier = ReadValid("Tier (1 = Standard, 2 = Premium)", t => _players.CheckTier(t));
        var p = _players.AddPlayer(name, tier);
        Console.WriteLine($"Added {p}.");
    }

    private void UpdatePlayer()
    {
        var p = PickPlayer("Player Id to update");
        if (p == null) return;
        string name = ReadValid($"New username, 4-20 letters, digits or _ (Enter to keep '{p.Username}')",
                                n => _players.CheckUsername(n, p.Id), allowEmpty: true);
        string tier = ReadValid($"New tier: 1 = Standard, 2 = Premium (Enter to keep {p.GetTier()})",
                                t => _players.CheckTier(t), allowEmpty: true);
        var updated = _players.UpdatePlayer(p.Id, name, tier);
        Console.WriteLine($"Updated: {updated}.");
    }

    private void DeletePlayer()
    {
        var p = PickPlayer("Player Id to delete");
        if (p == null) return;
        bool sure = InputReader.ReadYesNo(
            $"Delete '{p.Username}' and their {p.Records.Count} stats record(s)? This cannot be undone (y/n)");
        if (!sure) { Console.WriteLine("Cancelled. Nothing was deleted."); return; }
        var removed = _players.DeletePlayer(p.Id);
        Console.WriteLine($"Deleted {removed}.");
    }

    /// <summary>Lists players, asks for an Id and returns that player (or null with a message).</summary>
    private Player? PickPlayer(string prompt)
    {
        if (_players.GetAll().Count == 0) { Console.WriteLine("There are no players yet. Use option 1 to add one."); return null; }
        ListPlayers(_players.GetAll());
        int id = InputReader.ReadInt(prompt, 1);
        var p = _players.FindById(id);
        if (p == null) Console.WriteLine($"No player with Id {id}. Check the list above and try again.");
        return p;
    }

    // ---------- games ----------

    private void AddGame()
    {
        string title = ReadValid("Game title (1-50 characters)", t => _games.CheckTitle(t));
        string genre = ReadValid("Genre (1-30 characters)", g => _games.CheckGenre(g));
        var g = _games.AddGame(title, genre);
        Console.WriteLine($"Added game #{g.Id} '{g.Title}'.");
    }

    private void UpdateGame()
    {
        var g = PickGame("Game Id to update");
        if (g == null) return;
        string title = ReadValid($"New title (Enter to keep '{g.Title}')", t => _games.CheckTitle(t, g.Id), allowEmpty: true);
        string genre = ReadValid($"New genre (Enter to keep '{g.Genre}')", x => _games.CheckGenre(x), allowEmpty: true);
        var updated = _games.UpdateGame(g.Id, title, genre);
        Console.WriteLine($"Updated game #{updated.Id}: '{updated.Title}' ({updated.Genre}).");
    }

    private void DeleteGame()
    {
        var g = PickGame("Game Id to delete");
        if (g == null) return;
        int affected = _games.CountRecordsForGame(g.Id);
        string warning = affected == 0
            ? $"Delete '{g.Title}'? (y/n)"
            : $"{affected} player(s) have stats for '{g.Title}'. Those stats will be deleted too. Delete anyway? (y/n)";
        if (!InputReader.ReadYesNo(warning)) { Console.WriteLine("Cancelled. Nothing was deleted."); return; }
        var (game, removed) = _games.DeleteGame(g.Id);
        Console.WriteLine($"Deleted game '{game.Title}' and {removed} stats record(s).");
    }

    private Game? PickGame(string prompt)
    {
        if (_games.GetAll().Count == 0) { Console.WriteLine("There are no games yet. Use option 5 to add one."); return null; }
        ListGames();
        int id = InputReader.ReadInt(prompt, 1);
        var g = _games.FindById(id);
        if (g == null) Console.WriteLine($"No game with Id {id}. Check the list above and try again.");
        return g;
    }

    private void ListGames()
    {
        if (_games.GetAll().Count == 0) { Console.WriteLine("No games yet. Use option 5 to add one."); return; }
        Console.WriteLine($"\n{"Id",-4}{"Title",-30}{"Genre",-15}");
        foreach (var g in _games.GetAll()) Console.WriteLine($"{g.Id,-4}{g.Title,-30}{g.Genre,-15}");
    }

    // ---------- listing, stats, search ----------

    /// <summary>Shows the players table. With full = true it also shows the "PLAYER LIST" heading and the badge levels.</summary>
    private void ListPlayers(IEnumerable<Player> players, bool full = false)
    {
        var list = players.ToList();
        if (list.Count == 0) { Console.WriteLine("No players to show."); return; }
        if (full) Console.WriteLine("\n========== PLAYER LIST ==========");
        var best = list.Select(p => _games.DescribeBestScore(p)).ToList();
        int bestWidth = Math.Max("Overall best score".Length, best.Max(t => t.Length)) + 2;
        Console.WriteLine($"\n{"Id",-4}{"Username",-20}{"Tier",-10}{"Total hours",13}  {"Overall best score".PadRight(bestWidth)}{"Badge",-9}Games");
        for (int i = 0; i < list.Count; i++)
        {
            var p = list[i];
            Console.WriteLine($"{p.Id,-4}{p.Username,-20}{p.GetTier(),-10}{PlayTime.Format(p.TotalHours),13}  {best[i].PadRight(bestWidth)}{p.GetBadge(),-9}{GamesText(p)}");
        }
        if (full)
        {
            Console.WriteLine();
            Console.Write(BadgeLevels.LegendText());
        }
    }

    /// <summary>Game names for the players table, or "-" when the player has no stats yet.</summary>
    private string GamesText(Player p)
    {
        var titles = _games.GetTitlesFor(p);
        return titles.Count == 0 ? "-" : string.Join(", ", titles);
    }

    private void ShowPlayerDetails(Player p)
    {
        Console.WriteLine($"\n{p}  joined {p.JoinedOn:yyyy-MM-dd}  badge: {p.GetBadge()}");
        Console.WriteLine($"  Total hours: {PlayTime.Format(p.TotalHours)}");
        Console.WriteLine($"  Overall best score: {_games.DescribeBestScore(p)}");
        Console.WriteLine($"  {BadgeLevels.NextLevelHint(p.TotalHours, p.BestScore)}");
        var insight = p.GetExtraInsight(); // polymorphism: only Premium returns a line
        if (insight != null) Console.WriteLine($"  {insight}");
        if (p.Records.Count == 0) { Console.WriteLine("  (no game stats yet)"); return; }
        Console.WriteLine("  Best score in each game:");
        foreach (var r in p.Records)
            Console.WriteLine($"    {_games.GetTitle(r.GameId),-28}{r.HighScore,9:N0}   {PlayTime.Format(r.HoursPlayed),9} played   last {r.LastPlayed:yyyy-MM-dd}");
    }

    /// <summary>Option 9: adds a play session to a player's stats for one game.</summary>
    private void RecordSession()
    {
        var player = PickPlayer("Player Id");
        if (player == null) return;
        var game = PickGame("Game Id");
        if (game == null) return;

        double hours = InputReader.ReadHours("Time played this session (e.g. 2.5 hours, 45 min, 1h 30m; max 24 hours)", 24);
        int score = InputReader.ReadInt("Score achieved (0 or more)", 0);

        var rec = _players.RecordSession(player.Id, game.Id, hours, score);
        Console.WriteLine($"Saved. Now {PlayTime.Format(rec.HoursPlayed)} played, high score {rec.HighScore:N0}.");
    }

    /// <summary>
    /// Option 10: overwrites the hours and score of a game record that already exists.
    /// Steps: choose a player, see that player's game records, choose one of them, enter the new values.
    /// It never creates a record; a game with no record is sent to Record Play Session.
    /// </summary>
    private void OverwriteStats()
    {
        // 1. an existing player
        var player = PickPlayer("Player Id to update");
        if (player == null) return;
        if (player.Records.Count == 0)
        {
            Console.WriteLine($"{player.Username} has no game records yet. Use Record Play Session (option 9) to add one.");
            return;
        }

        // 2. that player's existing game records
        Console.WriteLine($"\nGame records for {player.Username}:");
        Console.WriteLine($"{"Game Id",-9}{"Game",-28}{"Time played",12}{"Best score",12}");
        foreach (var r in player.Records)
            Console.WriteLine($"{r.GameId,-9}{_games.GetTitle(r.GameId),-28}{PlayTime.Format(r.HoursPlayed),12}{r.HighScore,12:N0}");

        // 3. an existing game record
        int gameId = InputReader.ReadInt("Game Id to overwrite (from the list above)", 1);
        var record = player.Records.FirstOrDefault(r => r.GameId == gameId);
        if (record == null)
        {
            Console.WriteLine(_games.FindById(gameId) == null
                ? $"No game with Id {gameId}. Choose a Game Id from the list above."
                : PlayerService.NoStatsMessage);
            return;
        }

        // 4. overwrite only its hours and score (Enter keeps a value)
        double oldHours = record.HoursPlayed;
        int oldScore = record.HighScore;
        string title = _games.GetTitle(gameId);
        Console.WriteLine($"Current stats for {player.Username} in {title}: {PlayTime.Format(oldHours)} played, best score {oldScore:N0}.");

        double hours = InputReader.ReadHoursOrKeep(
                           $"New total time played (Enter to keep {PlayTime.Format(oldHours)}; e.g. 2.5, 45 min, 1h 30m)", 100000)
                       ?? oldHours;
        int score = InputReader.ReadIntOrDefault($"New best score (Enter to keep {oldScore:N0})", 0, int.MaxValue, oldScore);

        if (hours == oldHours && score == oldScore)
        {
            Console.WriteLine("Nothing changed: both values are the same as before.");
            return;
        }

        var rec = _players.OverwriteStats(player.Id, gameId, hours, score);
        Console.WriteLine($"Overwritten: {title} for {player.Username}: " +
                          $"time {PlayTime.Format(oldHours)} -> {PlayTime.Format(rec.HoursPlayed)}, " +
                          $"best score {oldScore:N0} -> {rec.HighScore:N0}.");
    }

    private void ShowGameHistory()
    {
        if (_players.GetAll().Count == 0) { Console.WriteLine("There are no players yet. Use option 1 to add one."); return; }
        ListPlayers(_players.GetAll());
        int id = InputReader.ReadIntOrDefault("Player Id (Enter for all players)", 1, int.MaxValue, 0);

        IEnumerable<Player> chosen = _players.GetAll();
        if (id != 0)
        {
            var p = _players.FindById(id);
            if (p == null) { Console.WriteLine($"No player with Id {id}. Check the list above and try again."); return; }
            chosen = new[] { p };
        }
        Console.WriteLine();
        Console.WriteLine(_reports.BuildGameHistory(chosen));
    }

    private void SearchById()
    {
        int id = InputReader.ReadInt("Player Id to search (binary search)", 1);
        var p = _players.FindById(id);
        if (p == null) Console.WriteLine($"No player with Id {id}. Use option 2 to see all players.");
        else ShowPlayerDetails(p);
    }

    private void SearchByUsername()
    {
        string text = InputReader.ReadString("Username (or part of it)");
        var exact = _players.FindByUsername(text);
        if (exact != null) { ShowPlayerDetails(exact); return; }
        var partial = _players.SearchUsernameContains(text);
        if (partial.Count == 0) Console.WriteLine($"No player matches '{text}'.");
        else { Console.WriteLine($"No exact match; {partial.Count} partial match(es):"); ListPlayers(partial); }
    }

    private void SortPlayers()
    {
        Console.WriteLine("Sort by: 1 Username  2 Most hours  3 Highest score  4 Id");
        int by = InputReader.ReadInt("Choice", 1, 4);
        Console.WriteLine("Algorithm: 1 Bubble (manual)  2 Built-in");
        int alg = InputReader.ReadInt("Choice", 1, 2);

        IComparer<Player> comparer = by switch
        {
            1 => PlayerComparers.ByUsername,
            2 => PlayerComparers.ByHoursDesc,
            3 => PlayerComparers.ByScoreDesc,
            _ => PlayerComparers.ById
        };
        var strategy = _strategies[alg - 1];
        Console.WriteLine($"Sorted using {strategy.Name}:");
        ListPlayers(_players.GetSorted(strategy, comparer), full: true);
    }

    // ---------- reports ----------

    private void ShowReports()
    {
        if (_players.GetAll().Count == 0) { Console.WriteLine("There are no players yet. Use option 1 to add one."); return; }
        int count = InputReader.ReadIntOrDefault("How many players per list? (1-50, Enter for 5)", 1, 50, 5);
        Console.WriteLine();
        Console.WriteLine(_reports.BuildReport(count));
    }

    private void ExportReport()
    {
        if (_players.GetAll().Count == 0) { Console.WriteLine("There are no players yet, so there is nothing to export."); return; }
        int count = InputReader.ReadIntOrDefault("How many players per list? (1-50, Enter for 5)", 1, 50, 5);

        string report = _reports.BuildReport(count);                       // 1. build the report once
        Console.WriteLine();
        Console.WriteLine(report);                                         // 2. show it on screen
        string path = _reports.SaveReportText(_exportFolder, report);      // 3. save the same text to the TXT file
        Console.WriteLine($"Report saved to:\n  {path}");                  // 4. show where it was saved
    }

    private void CompareSorts()
    {
        if (_players.GetAll().Count == 0) { Console.WriteLine("There are no players yet. Use option 1 to add one."); return; }
        var all = _players.GetAll();
        Console.WriteLine($"Sorting {all.Count} real players by hours played (descending):");
        PrintBenchmark(SortBenchmark.Run(all, PlayerComparers.ByHoursDesc, _strategies, 1));
        Console.WriteLine("\nSame data repeated 1000x for measurable timings:");
        PrintBenchmark(SortBenchmark.Run(all, PlayerComparers.ByHoursDesc, _strategies, 1000));
    }

    private static void PrintBenchmark(IEnumerable<SortBenchmark.Result> results)
    {
        foreach (var r in results)
            Console.WriteLine($"  {r.Name,-28}{r.Milliseconds,10:0.000} ms   order correct: {(r.MatchesBuiltIn ? "yes" : "NO")}");
    }
}
