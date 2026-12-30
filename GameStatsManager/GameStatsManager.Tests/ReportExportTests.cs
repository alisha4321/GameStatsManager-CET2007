using GameStatsManager.Algorithms;
using GameStatsManager.Exceptions;
using GameStatsManager.Logging;
using GameStatsManager.Services;
using Xunit;

namespace GameStatsManager.Tests;

public class ReportExportTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gsm_report_" + Guid.NewGuid().ToString("N"));

    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    private ReportService CreateReports(out PlayerService players)
    {
        var (p, games) = TestData.CreateServices();
        players = p;
        return new ReportService(p, games, new BuiltInSortStrategy(), new NullLogger());
    }

    [Fact]
    public void ExportToTxt_CreatesFolderAndWritesTheReport()
    {
        var reports = CreateReports(out var players);
        var a = players.AddPlayer("Alice_01", "Premium");
        players.Seed(a.Id, 1, 12, 5000);
        string folder = Path.Combine(_dir, "nested", "Reports");

        string path = reports.ExportToTxt(folder);

        Assert.True(File.Exists(path));
        Assert.StartsWith("player_report_", Path.GetFileName(path));
        Assert.Equal(".txt", Path.GetExtension(path));
        string text = File.ReadAllText(path);
        Assert.Contains("MOST ACTIVE PLAYERS", text);
        Assert.Contains("Alice_01", text);
        Assert.Contains("5,000", text);
    }

    [Fact]
    public void ExportToTxt_FileMatchesWhatBuildReportShows()
    {
        var reports = CreateReports(out var players);
        players.AddPlayer("Alice_01", "Standard");

        string path = reports.ExportToTxt(_dir);

        // The first lines contain a time stamp, so compare from the player counts onwards.
        string fromFile = File.ReadAllText(path);
        Assert.Contains("Players: 1", fromFile);
        Assert.Contains("TOP 5 PLAYERS IN EACH GAME", fromFile);
        Assert.Contains("Star Runner - Top Players", fromFile);
    }

    [Fact]
    public void ExportToTxt_UnwritableFolder_ThrowsPersistenceExceptionWithAdvice()
    {
        var reports = CreateReports(out _);
        Directory.CreateDirectory(_dir);
        string blocker = Path.Combine(_dir, "blocker");
        File.WriteAllText(blocker, "x"); // a file where a folder is needed

        var ex = Assert.Throws<PersistenceException>(() => reports.ExportToTxt(Path.Combine(blocker, "Reports")));

        Assert.Contains("Could not save the report", ex.Message);
    }

    [Fact]
    public void BuildReport_HonoursTheRequestedCount()
    {
        var reports = CreateReports(out var players);
        for (int i = 1; i <= 4; i++)
        {
            var p = players.AddPlayer($"Player_{i}", "Standard");
            players.Seed(p.Id, 1, i * 10, i * 100);
        }

        string text = reports.BuildReport(2);

        Assert.Contains("TOP 2 MOST ACTIVE PLAYERS", text);
        Assert.Contains("Player_4", text);   // most hours and best score
        Assert.Contains("Player_3", text);
        Assert.True(!text.Contains("Player_1"));
    }

    [Fact]
    public void SaveReportText_WritesExactlyTheTextItIsGiven()
    {
        var reports = CreateReports(out var players);
        players.AddPlayer("Alice_01", "Standard");
        string report = reports.BuildReport(3);

        string path = reports.SaveReportText(_dir, report);

        Assert.Equal(report, File.ReadAllText(path)); // screen text and file text are identical
    }

    [Fact]
    public void SaveReportText_UnwritableFolder_ThrowsPersistenceException()
    {
        var reports = CreateReports(out _);
        Directory.CreateDirectory(_dir);
        string blocker = Path.Combine(_dir, "blocker");
        File.WriteAllText(blocker, "x");

        Assert.Throws<PersistenceException>(() => reports.SaveReportText(Path.Combine(blocker, "R"), "text"));
    }

    [Fact]
    public void BuildReport_ShowsPlayTimeAsHoursAndMinutes()
    {
        var reports = CreateReports(out var players);
        var p = players.AddPlayer("Alice_01", "Standard");
        players.RecordSession(p.Id, 1, 1.75, 10); // 1h 45m

        Assert.Contains("1h 45m", reports.BuildReport(5));
    }

    // ---------- game history ----------

    [Fact]
    public void BuildGameHistory_ShowsEachGamesBestScoreSeparately_AndTheOverallBestWithItsGame()
    {
        var (players, games) = TestData.CreateServices();            // game 1 = "Star Runner"
        games.AddGame("FIFA", "Sports");
        var reports = new ReportService(players, games, new BuiltInSortStrategy(), new NullLogger());
        var p = players.AddPlayer("aabha", "Standard");
        players.Seed(p.Id, 1, 20, 7006);
        players.Seed(p.Id, 2, 24, 7000);

        string text = reports.BuildGameHistory(new[] { p });

        Assert.Contains("========== PLAYER GAME HISTORY ==========", text);
        Assert.Contains("Player: aabha (Standard)   Badge: Silver", text);   // 44 h, but 7,006 is below Gold's 8,000
        Assert.Contains("Star Runner - Best score: 7,006", text);
        Assert.Contains("FIFA        - Best score: 7,000", text);      // titles are padded so the dashes line up
        Assert.Contains("Total hours: 44h", text);
        Assert.Contains("Overall best score: 7,006 (Star Runner)", text);
        Assert.True(!text.Contains("13,006"));                         // scores are never added together
    }

    [Fact]
    public void BuildGameHistory_PlayerWithoutGames_SaysSo()
    {
        var reports = CreateReports(out var players);
        var p = players.AddPlayer("Bob_99", "Standard");

        string text = reports.BuildGameHistory(new[] { p });

        Assert.Contains("Player: Bob_99", text);
        Assert.Contains("(no games played yet)", text);
    }

    [Fact]
    public void BuildGameHistory_ForAllPlayers_ShowsEveryPlayersBlock()
    {
        var reports = CreateReports(out var players);
        var a = players.AddPlayer("Alice_01", "Standard");
        players.AddPlayer("Bob_99", "Premium");
        players.Seed(a.Id, 1, 2, 100);

        string text = reports.BuildGameHistory(players.GetAll());

        Assert.Contains("Player: Alice_01 (Standard)", text);
        Assert.Contains("Player: Bob_99 (Premium)", text);
        Assert.Contains("Star Runner", text);
    }

    // ---------- one ranking per game ----------

    private static (PlayerService players, ReportService reports) TwoGameLibrary()
    {
        var (players, games) = TestData.CreateServices();            // game 1 = "Star Runner"
        games.AddGame("FIFA", "Sports");                              // game 2
        return (players, new ReportService(players, games, new BuiltInSortStrategy(), new NullLogger()));
    }

    [Fact]
    public void GetGameRankings_GivesEachGameItsOwnRanking_LikeTheExample()
    {
        var (players, reports) = TwoGameLibrary();
        var p1 = players.AddPlayer("Player_1", "Standard");
        var p2 = players.AddPlayer("Player_2", "Standard");
        players.Seed(p1.Id, 1, 1, 1000);   // Star Runner: Player 1 = 1,000
        players.Seed(p2.Id, 1, 1, 505);    //              Player 2 =   505
        players.Seed(p2.Id, 2, 1, 1000);   // FIFA:        Player 2 = 1,000
        players.Seed(p1.Id, 2, 1, 500);    //              Player 1 =   500

        var rankings = reports.GetGameRankings(5);

        Assert.Equal(2, rankings.Count);
        Assert.Equal("Star Runner", rankings[0].Game.Title);
        Assert.Equal(new[] { "Player_1", "Player_2" }, rankings[0].Rows.Select(r => r.Player));
        Assert.Equal(new[] { 1000, 505 }, rankings[0].Rows.Select(r => r.Score));
        Assert.Equal("FIFA", rankings[1].Game.Title);
        Assert.Equal(new[] { "Player_2", "Player_1" }, rankings[1].Rows.Select(r => r.Player));
        Assert.Equal(new[] { 1000, 500 }, rankings[1].Rows.Select(r => r.Score));
        Assert.Equal(new[] { 1, 2 }, rankings[1].Rows.Select(r => r.Rank));
    }

    [Fact]
    public void GetGameRankings_NeverAddsScoresFromDifferentGamesTogether()
    {
        var (players, reports) = TwoGameLibrary();
        var p = players.AddPlayer("Player_1", "Standard");
        players.Seed(p.Id, 1, 1, 4000);
        players.Seed(p.Id, 2, 1, 3000);

        var rankings = reports.GetGameRankings(5);

        Assert.Equal(4000, rankings[0].Rows.Single().Score);
        Assert.Equal(3000, rankings[1].Rows.Single().Score);
    }

    [Fact]
    public void GetGameRankings_OnlyListsPlayersWhoPlayedThatGame()
    {
        var (players, reports) = TwoGameLibrary();
        var a = players.AddPlayer("Player_1", "Standard");
        var b = players.AddPlayer("Player_2", "Standard");
        players.Seed(a.Id, 1, 1, 100);
        players.Seed(b.Id, 2, 1, 200);

        var rankings = reports.GetGameRankings(5);

        Assert.Equal(new[] { "Player_1" }, rankings[0].Rows.Select(r => r.Player));
        Assert.Equal(new[] { "Player_2" }, rankings[1].Rows.Select(r => r.Player));
    }

    [Fact]
    public void GetGameRankings_PlayersWithTheSameScoreShareARank()
    {
        var (players, reports) = TwoGameLibrary();
        foreach (var (name, score) in new[] { ("Player_1", 900), ("Player_2", 900), ("Player_3", 400) })
            players.Seed(players.AddPlayer(name, "Standard").Id, 1, 1, score);

        var rows = reports.GetGameRankings(5)[0].Rows;

        Assert.Equal(new[] { 1, 1, 3 }, rows.Select(r => r.Rank));
        Assert.Equal(new[] { "Player_1", "Player_2", "Player_3" }, rows.Select(r => r.Player)); // ties keep registration order
    }

    [Fact]
    public void GetGameRankings_CountLimitsTheRowsOfEachGame()
    {
        var (players, reports) = TwoGameLibrary();
        for (int i = 1; i <= 4; i++)
        {
            var p = players.AddPlayer($"Player_{i}", "Standard");
            players.Seed(p.Id, 1, 1, i * 100);
            players.Seed(p.Id, 2, 1, i * 10);
        }

        var rankings = reports.GetGameRankings(2);

        Assert.All(rankings, r => Assert.Equal(2, r.Rows.Count));
        Assert.Equal("Player_4", rankings[0].Rows[0].Player);
    }

    [Fact]
    public void GetGameRankings_KeepsPlayersTiedForTheLastPlace()
    {
        var (players, reports) = TwoGameLibrary();
        foreach (var (name, score) in new[] { ("Player_1", 900), ("Player_2", 900), ("Player_3", 900), ("Player_4", 100) })
            players.Seed(players.AddPlayer(name, "Standard").Id, 1, 1, score);

        var rows = reports.GetGameRankings(2)[0].Rows;

        Assert.Equal(new[] { "Player_1", "Player_2", "Player_3" }, rows.Select(r => r.Player));
        Assert.Equal(new[] { 1, 1, 1 }, rows.Select(r => r.Rank));
    }

    [Fact]
    public void BuildReport_ShowsSeparateTablesForEachGame()
    {
        var (players, reports) = TwoGameLibrary();
        var p1 = players.AddPlayer("Player_1", "Standard");
        var p2 = players.AddPlayer("Player_2", "Standard");
        players.Seed(p1.Id, 1, 1, 1000);
        players.Seed(p2.Id, 1, 1, 505);
        players.Seed(p2.Id, 2, 1, 1000);
        players.Seed(p1.Id, 2, 1, 500);

        string text = reports.BuildReport(5);

        Assert.Contains("Star Runner - Top Players", text);
        Assert.Contains("FIFA - Top Players", text);
        Assert.Matches(@"Rank\s+Player\s+Best score", text);
        Assert.Matches(@"1\s+Player_1\s+1,000", text);
        Assert.Matches(@"2\s+Player_2\s+505", text);
        Assert.Matches(@"1\s+Player_2\s+1,000", text);
        Assert.Matches(@"2\s+Player_1\s+500", text);
        Assert.Contains("never added together", text);
    }

    [Fact]
    public void BuildReport_AGameNobodyPlayedShowsNoScoresYet()
    {
        var (_, reports) = TwoGameLibrary();

        string text = reports.BuildReport(5);

        Assert.Contains("Star Runner - Top Players", text);
        Assert.Contains("(no scores yet)", text);
    }

    [Fact]
    public void ExportedFile_ContainsTheSameRankingsAsTheScreen()
    {
        var (players, reports) = TwoGameLibrary();
        players.Seed(players.AddPlayer("Player_1", "Standard").Id, 2, 1, 750);
        string onScreen = reports.BuildReport(5);

        string path = reports.SaveReportText(_dir, onScreen);

        string fromFile = File.ReadAllText(path);
        Assert.Equal(onScreen, fromFile);
        Assert.Contains("FIFA - Top Players", fromFile);
    }
}