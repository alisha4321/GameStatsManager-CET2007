using GameStatsManager.Interfaces;
using GameStatsManager.Models;

namespace GameStatsManager.Tests;

/// <summary>In-memory repository so service tests never touch the disk.</summary>
public class InMemoryRepository<T> : IRepository<T> where T : BaseEntity
{
    private readonly List<T> _items = new();
    public IReadOnlyList<T> GetAll() => _items;
    public T? GetById(int id) => _items.FirstOrDefault(i => i.Id == id);
    public void Add(T item) { _items.Add(item); _items.Sort((a, b) => a.Id.CompareTo(b.Id)); }
    public bool Remove(int id) { var i = GetById(id); return i != null && _items.Remove(i); }
    public int NextId() => _items.Count == 0 ? 1 : _items.Max(i => i.Id) + 1;
    public void Load() { }
    public void Save() { }
}

public static class TestData
{
    public static (Services.PlayerService players, Services.GameService games) CreateServices()
    {
        var log = new Logging.NullLogger();
        var gameRepo = new InMemoryRepository<Game>();
        var playerRepo = new InMemoryRepository<Player>();
        var games = new Services.GameService(gameRepo, playerRepo, log);
        games.AddGame("Star Runner", "Platformer");
        var players = new Services.PlayerService(playerRepo, gameRepo, log);
        return (players, games);
    }

    public static Player MakePlayer(int id, string name, double hours, int score)
    {
        var p = new StandardPlayer { Id = id, Username = name };
        p.Records.Add(new GameRecord { GameId = 1, HoursPlayed = hours, HighScore = score });
        return p;
    }
}

public static class PlayerServiceTestExtensions
{
    /// <summary>Test set-up only: gives a player a stats record for a game with any hours and score.</summary>
    public static void Seed(this Services.PlayerService players, int playerId, int gameId, double hours, int score)
    {
        var player = players.FindById(playerId) ?? throw new InvalidOperationException("No such player in the test.");
        var record = player.Records.FirstOrDefault(r => r.GameId == gameId);
        if (record == null)
        {
            record = new GameRecord { GameId = gameId };
            player.Records.Add(record);
        }
        record.HoursPlayed = hours;
        record.HighScore = score;
    }
}
