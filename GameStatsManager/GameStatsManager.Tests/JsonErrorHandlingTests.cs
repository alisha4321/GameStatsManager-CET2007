using GameStatsManager.Exceptions;
using GameStatsManager.Factories;
using GameStatsManager.Logging;
using GameStatsManager.Models;
using GameStatsManager.Persistence;
using Xunit;

namespace GameStatsManager.Tests;

/// <summary>Covers the ways a JSON data file can be missing, empty, damaged or locked.</summary>
public class JsonErrorHandlingTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gsm_json_" + Guid.NewGuid().ToString("N"));

    public JsonErrorHandlingTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    private string Write(string name, string content)
    {
        string path = Path.Combine(_dir, name);
        File.WriteAllText(path, content);
        return path;
    }

    private static JsonRepository<Player> PlayersRepo(string path) =>
        new(path, new NullLogger(), DataValidators.ForPlayer);

    private const string GoodPlayer =
        @"{""$type"":""standard"",""Id"":1,""Username"":""Good_1"",""Records"":[{""GameId"":1,""HoursPlayed"":2,""HighScore"":10}]}";

    [Fact]
    public void Load_ValidFile_HasNoMessage()
    {
        var repo = PlayersRepo(Write("p.json", "[" + GoodPlayer + "]"));

        repo.Load();

        Assert.Single(repo.GetAll());
        Assert.Null(repo.LoadMessage);
    }

    [Fact]
    public void Load_EmptyFile_StartsEmptyWithMessage_AndNoBackup()
    {
        string path = Write("empty.json", "   \n ");
        var repo = PlayersRepo(path);

        repo.Load();

        Assert.Empty(repo.GetAll());
        Assert.Contains("was empty", repo.LoadMessage!);
        Assert.Empty(Directory.GetFiles(_dir, "empty.json.corrupt-*"));
    }

    [Fact]
    public void Load_RootIsAnObjectNotAList_IsTreatedAsDamaged()
    {
        var repo = PlayersRepo(Write("obj.json", @"{ ""Id"": 1 }"));

        repo.Load();

        Assert.Empty(repo.GetAll());
        Assert.Contains("list of records", repo.LoadMessage!);
        Assert.Single(Directory.GetFiles(_dir, "obj.json.corrupt-*"));
    }

    [Fact]
    public void Load_NotJsonAtAll_StartsEmpty_AndExplainsWhy()
    {
        var repo = PlayersRepo(Write("junk.json", "hello, this is not json"));

        repo.Load();

        Assert.Empty(repo.GetAll());
        Assert.Contains("not valid JSON", repo.LoadMessage!);
        Assert.Single(Directory.GetFiles(_dir, "junk.json.corrupt-*"));
    }

    [Fact]
    public void Load_OneUnreadableRecord_IsSkipped_AndGoodRecordsAreKept()
    {
        string json = "[" + GoodPlayer + @",{""$type"":""alien"",""Id"":2,""Username"":""Bad_2""}]";
        var repo = PlayersRepo(Write("mixed.json", json));

        repo.Load();

        Assert.Single(repo.GetAll());
        Assert.Equal("Good_1", repo.GetAll()[0].Username);
        Assert.Contains("1 damaged record(s)", repo.LoadMessage!);
        Assert.Single(Directory.GetFiles(_dir, "mixed.json.corrupt-*")); // original kept for recovery
    }

    [Fact]
    public void Load_RecordFailingValidation_IsSkipped()
    {
        string negative = @"{""$type"":""standard"",""Id"":2,""Username"":""Neg_2"",""Records"":[{""GameId"":1,""HoursPlayed"":-5,""HighScore"":1}]}";
        string noName = @"{""$type"":""standard"",""Id"":3,""Username"":"""",""Records"":[]}";
        string nullRecords = @"{""$type"":""standard"",""Id"":4,""Username"":""Null_4"",""Records"":null}";
        var repo = PlayersRepo(Write("v.json", $"[{GoodPlayer},{negative},{noName},{nullRecords}]"));

        repo.Load();

        Assert.Single(repo.GetAll());
        Assert.Contains("3 damaged record(s)", repo.LoadMessage!);
    }

    [Fact]
    public void Load_IdZeroOrMissing_IsSkipped()
    {
        string zero = @"{""$type"":""standard"",""Id"":0,""Username"":""Zero_0"",""Records"":[]}";
        string missing = @"{""$type"":""standard"",""Username"":""NoId_x"",""Records"":[]}";
        var repo = PlayersRepo(Write("ids.json", $"[{GoodPlayer},{zero},{missing}]"));

        repo.Load();

        Assert.Single(repo.GetAll());
    }

    [Fact]
    public void Load_RepeatedIds_KeepsTheFirstOnly_AndReportsIt()
    {
        string dup = @"{""$type"":""premium"",""Id"":1,""Username"":""Copy_1"",""Records"":[]}";
        var repo = PlayersRepo(Write("dup.json", $"[{GoodPlayer},{dup}]"));

        repo.Load();

        Assert.Single(repo.GetAll());
        Assert.Equal("Good_1", repo.GetAll()[0].Username);
        Assert.Contains("1 damaged record(s)", repo.LoadMessage!);
    }

    [Fact]
    public void Load_EveryRecordBad_IsTreatedAsADamagedFile()
    {
        var repo = PlayersRepo(Write("allbad.json", @"[{""$type"":""alien"",""Id"":1}]"));

        repo.Load();

        Assert.Empty(repo.GetAll());
        Assert.Contains("none of its records could be read", repo.LoadMessage!);
    }

    [Fact]
    public void Load_DamagedTwice_KeepsBothBackups()
    {
        string path = Write("twice.json", "[ not json");
        var repo = PlayersRepo(path);
        repo.Load();
        Thread.Sleep(20);
        File.WriteAllText(path, "{ also not json");

        repo.Load();

        Assert.Equal(2, Directory.GetFiles(_dir, "twice.json.corrupt-*").Length);
    }

    [Fact]
    public void Load_LockedFile_ThrowsPersistenceException_WithAdvice()
    {
        string path = Write("locked.json", "[" + GoodPlayer + "]");
        var repo = PlayersRepo(path);

        using var locker = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var ex = Assert.Throws<PersistenceException>(() => repo.Load());

        Assert.Contains("Could not read 'locked.json'", ex.Message);
        Assert.Contains("Close any program", ex.Message);
    }

    [Fact]
    public void Save_KeepsTheLastGoodVersionAsBak_AndLeavesNoTempFile()
    {
        string path = Path.Combine(_dir, "players.json");
        var repo = PlayersRepo(path);
        repo.Add(PlayerFactory.Create("Standard", 1, "One_1"));
        repo.Save();
        repo.Add(PlayerFactory.Create("Standard", 2, "Two_2"));

        repo.Save();

        string bak = File.ReadAllText(path + ".bak");
        Assert.Contains("One_1", bak);
        Assert.True(!bak.Contains("Two_2"));
        Assert.Contains("Two_2", File.ReadAllText(path));
        Assert.True(!File.Exists(path + ".tmp"));
    }

    [Fact]
    public void Save_ToUnwritableLocation_ThrowsPersistenceException_WithAdvice()
    {
        string blocker = Write("blocker", "x");
        var repo = PlayersRepo(Path.Combine(blocker, "players.json"));

        var ex = Assert.Throws<PersistenceException>(() => repo.Save());

        Assert.Contains("Could not save", ex.Message);
        Assert.Contains("disk space", ex.Message);
    }

    [Fact]
    public void RecordsAreStillRemovable_AndRemovalPersists()
    {
        string path = Path.Combine(_dir, "rm.json");
        var repo = PlayersRepo(path);
        repo.Add(PlayerFactory.Create("Standard", 1, "One_1"));
        repo.Add(PlayerFactory.Create("Premium", 2, "Two_2"));
        repo.Save();

        Assert.True(repo.Remove(1));
        Assert.True(!repo.Remove(1));
        repo.Save();

        var reloaded = PlayersRepo(path);
        reloaded.Load();
        Assert.Single(reloaded.GetAll());
        Assert.IsType<PremiumPlayer>(reloaded.GetById(2));
    }
}
