using GameStatsManager.Algorithms;
using GameStatsManager.Exceptions;
using GameStatsManager.Factories;
using GameStatsManager.Logging;
using GameStatsManager.Models;
using GameStatsManager.Persistence;
using GameStatsManager.Services;
using Xunit;

namespace GameStatsManager.Tests;

public class PersistenceAndReportTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gsm_tests_" + Guid.NewGuid().ToString("N"));

    public PersistenceAndReportTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact]
    public void JsonRepository_SaveThenLoad_PreservesDataAndConcreteTypes()
    {
        string path = Path.Combine(_dir, "players.json");
        var repo = new JsonRepository<Player>(path, new NullLogger());
        var premium = PlayerFactory.Create("Premium", 1, "Alice_01");
        premium.Records.Add(new GameRecord { GameId = 3, HoursPlayed = 12.5, HighScore = 777 });
        repo.Add(premium);
        repo.Add(PlayerFactory.Create("Standard", 2, "Bob_99"));
        repo.Save();

        var reloaded = new JsonRepository<Player>(path, new NullLogger());
        reloaded.Load();

        Assert.Equal(2, reloaded.GetAll().Count);
        Assert.IsType<PremiumPlayer>(reloaded.GetById(1));
        Assert.IsType<StandardPlayer>(reloaded.GetById(2));
        Assert.Equal(12.5, reloaded.GetById(1)!.TotalHours);
        Assert.Equal(777, reloaded.GetById(1)!.BestScore);
    }

    [Fact]
    public void JsonRepository_MissingFile_LoadsEmptyWithoutThrowing()
    {
        var repo = new JsonRepository<Player>(Path.Combine(_dir, "nope.json"), new NullLogger());

        repo.Load();

        Assert.Empty(repo.GetAll());
    }

    [Fact]
    public void JsonRepository_MalformedFile_StartsEmpty_AndKeepsBackup()
    {
        string path = Path.Combine(_dir, "bad.json");
        File.WriteAllText(path, "{ this is [ not valid json");
        var repo = new JsonRepository<Player>(path, new NullLogger());

        repo.Load();

        Assert.Empty(repo.GetAll());
        Assert.Single(Directory.GetFiles(_dir, "bad.json.corrupt-*")); // time-stamped backup
    }

    [Fact]
    public void JsonRepository_Add_DuplicateId_Throws()
    {
        var repo = new JsonRepository<Player>(Path.Combine(_dir, "p.json"), new NullLogger());
        repo.Add(PlayerFactory.Create("Standard", 1, "One_1"));

        Assert.Throws<DuplicateEntityException>(() => repo.Add(PlayerFactory.Create("Standard", 1, "Two_2")));
    }

    [Fact]
    public void JsonRepository_Save_ToInvalidLocation_ThrowsPersistenceException()
    {
        // A file used as if it were a directory cannot be created.
        string blocker = Path.Combine(_dir, "blocker");
        File.WriteAllText(blocker, "x");
        var repo = new JsonRepository<Player>(Path.Combine(blocker, "players.json"), new NullLogger());

        Assert.Throws<PersistenceException>(() => repo.Save());
    }

    [Fact]
    public void PlayerFactory_UnknownTier_Throws()
    {
        Assert.Throws<ValidationException>(() => PlayerFactory.Create("Gold", 1, "Someone"));
    }

    [Fact]
    public void ReportService_MostActiveAndPerGameRanking_AreOrderedCorrectly()
    {
        var (players, games) = TestData.CreateServices();
        var a = players.AddPlayer("Aaa_1", "Standard");
        var b = players.AddPlayer("Bbb_2", "Standard");
        var c = players.AddPlayer("Ccc_3", "Standard");
        players.Seed(a.Id, 1, 10, 900);
        players.Seed(b.Id, 1, 50, 100);
        players.Seed(c.Id, 1, 30, 500);
        var reports = new ReportService(players, games, new BuiltInSortStrategy(), new NullLogger());

        Assert.Equal(new[] { "Bbb_2", "Ccc_3" }, reports.MostActive(2).Select(p => p.Username));
        var ranking = reports.GetGameRankings(2).Single();           // only "Star Runner" exists
        Assert.Equal(new[] { "Aaa_1", "Ccc_3" }, ranking.Rows.Select(r => r.Player));
        Assert.Equal(new[] { 900, 500 }, ranking.Rows.Select(r => r.Score));
    }

    [Fact]
    public void OverwrittenStats_AreSavedToTheFile_AndSurviveARestart()
    {
        string playersFile = Path.Combine(_dir, "players.json");
        string gamesFile = Path.Combine(_dir, "games.json");
        var log = new NullLogger();

        // first run: record a session, then overwrite it with lower values
        var playerRepo = new JsonRepository<Player>(playersFile, log, DataValidators.ForPlayer);
        var gameRepo = new JsonRepository<Game>(gamesFile, log, DataValidators.ForGame);
        var games = new GameService(gameRepo, playerRepo, log);
        var players = new PlayerService(playerRepo, gameRepo, log);
        var game = games.AddGame("FIFA", "Sports");
        var alice = players.AddPlayer("Alice_01", "Standard");
        players.RecordSession(alice.Id, game.Id, 5, 900);
        players.OverwriteStats(alice.Id, game.Id, 2.5, 300);

        // second run: load everything again from the files
        var playerRepo2 = new JsonRepository<Player>(playersFile, log, DataValidators.ForPlayer);
        playerRepo2.Load();

        var record = playerRepo2.GetById(alice.Id)!.Records.Single();
        Assert.Equal(2.5, record.HoursPlayed);
        Assert.Equal(300, record.HighScore);
    }
}
