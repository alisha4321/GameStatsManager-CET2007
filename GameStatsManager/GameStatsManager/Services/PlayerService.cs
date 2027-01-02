using GameStatsManager.Algorithms;
using GameStatsManager.Exceptions;
using GameStatsManager.Factories;
using GameStatsManager.Interfaces;
using GameStatsManager.Models;

namespace GameStatsManager.Services;

/// <summary>Business logic for players and their statistics.</summary>
public class PlayerService
{
    private readonly IRepository<Player> _players;
    private readonly IRepository<Game> _games;
    private readonly IAppLogger _logger;

    public PlayerService(IRepository<Player> players, IRepository<Game> games, IAppLogger logger)
    {
        _players = players;
        _games = games;
        _logger = logger;
    }

    public IReadOnlyList<Player> GetAll() => _players.GetAll();

    public Player AddPlayer(string username, string tier)
    {
        username = (username ?? "").Trim();
        CheckUsername(username);

        var player = PlayerFactory.Create(tier, _players.NextId(), username);
        _players.Add(player);
        _players.Save();
        _logger.Info($"Player added: #{player.Id} '{player.Username}' ({player.GetTier()}).");
        return player;
    }

    /// <summary>
    /// Checks a username right away (format and duplicates). Throws a clear error if it cannot be used.
    /// Pass the player's own Id as exceptId when renaming, so keeping the same name is allowed.
    /// </summary>
    public void CheckUsername(string username, int exceptId = 0)
    {
        username = (username ?? "").Trim();
        var problem = UsernameProblem(username);
        if (problem != null) throw new ValidationException(problem);
        ThrowIfUsernameTaken(username, exceptId);
    }

    /// <summary>Checks a tier answer right away (1 / 2 / Standard / Premium).</summary>
    public void CheckTier(string tier)
    {
        if (!PlayerFactory.IsValidTier(tier))
            throw new ValidationException($"'{tier}' is not a tier. Enter 1 (Standard) or 2 (Premium).");
    }

    /// <summary>
    /// Changes the username and/or tier. A blank value keeps the current one.
    /// Changing the tier swaps in the other Player subclass and keeps the stats.
    /// </summary>
    public Player UpdatePlayer(int id, string? newUsername, string? newTier)
    {
        var player = FindById(id) ?? throw PlayerNotFound(id);
        string username = string.IsNullOrWhiteSpace(newUsername) ? player.Username : newUsername.Trim();
        bool renamed = !string.Equals(username, player.Username, StringComparison.Ordinal);

        Player? replacement = null;
        if (!string.IsNullOrWhiteSpace(newTier))
        {
            var candidate = PlayerFactory.Create(newTier, id, username); // throws for an unknown tier
            if (candidate.GetTier() != player.GetTier()) replacement = candidate;
        }

        if (!renamed && replacement == null)
            throw new ValidationException("Nothing to update: the username and tier are the same as before.");

        if (renamed) CheckUsername(username, exceptId: id);

        string before = player.ToString();
        if (replacement != null)
        {
            replacement.JoinedOn = player.JoinedOn;
            replacement.Records = player.Records;
            _players.Remove(id);
            _players.Add(replacement);
            player = replacement;
        }
        else
        {
            player.Username = username;
        }
        _players.Save();
        _logger.Info($"Player updated: {before} -> {player}.");
        return player;
    }

    /// <summary>Deletes a player and all of their stats. Returns the deleted player.</summary>
    public Player DeletePlayer(int id)
    {
        var player = FindById(id) ?? throw PlayerNotFound(id);
        _players.Remove(id);
        _players.Save();
        _logger.Info($"Player deleted: #{id} '{player.Username}' ({player.Records.Count} stats record(s)).");
        return player;
    }

    /// <summary>Binary search by Id (repository keeps players ordered by Id).</summary>
    public Player? FindById(int id) => SearchAlgorithms.BinarySearchById(_players.GetAll(), id);

    /// <summary>Linear search by exact username.</summary>
    public Player? FindByUsername(string username) =>
        SearchAlgorithms.LinearSearchByUsername(_players.GetAll(), (username ?? "").Trim());

    public List<Player> SearchUsernameContains(string text) =>
        SearchAlgorithms.LinearSearchContains(_players.GetAll(), (text ?? "").Trim());

    /// <summary>Adds a play session: hours accumulate, high score only ever goes up.</summary>
    public GameRecord RecordSession(int playerId, int gameId, double hours, int score)
    {
        ValidateStats(hours, score, maxHours: 24, what: "for one session");
        var (_, record) = GetOrCreateRecord(playerId, gameId);
        record.HoursPlayed += hours;
        if (score > record.HighScore) record.HighScore = score;
        record.LastPlayed = DateTime.Now;
        record.AddDailyScore(DateTime.Now, score);
        _players.Save();
        _logger.Info($"Session recorded: player #{playerId} game #{gameId} +{hours:0.##}h score {score} (best now {record.HighScore}).");
        return record;
    }

    /// <summary>Shown when someone tries to overwrite stats for a game the player has not played yet.</summary>
    public const string NoStatsMessage = "No existing statistics found for this game. Use Record Play Session to add it.";

    /// <summary>
    /// Overwrites the hours and score of a game record that ALREADY exists (used to correct mistakes).
    /// It never creates a record: a first session is added with <see cref="RecordSession"/>.
    /// </summary>
    public GameRecord OverwriteStats(int playerId, int gameId, double hours, int score)
    {
        ValidateStats(hours, score, maxHours: 100000, what: "in total");
        var player = FindById(playerId) ?? throw PlayerNotFound(playerId);
        if (_games.GetById(gameId) == null)
            throw new EntityNotFoundException($"No game with Id {gameId}. Use option 6 to see the game list.");

        var record = player.Records.FirstOrDefault(r => r.GameId == gameId)
                     ?? throw new EntityNotFoundException(NoStatsMessage);

        record.HoursPlayed = hours;
        // A correction means the latest entry was wrong, so remove it from the daily history.
        if (record.RecentScores.Count > 0)
            record.RecentScores.RemoveAt(record.RecentScores.Count - 1);
        record.HighScore = score;
        record.RecentScores.RemoveAll(d => d.Score > score); // drop scores that the correction shows were wrong
        record.LastPlayed = DateTime.Now;
        _players.Save();
        _logger.Info($"Stats overwritten: player #{playerId} game #{gameId} hours={hours:0.##} score={score}.");
        return record;
    }

    public List<Player> GetSorted(ISortStrategy strategy, IComparer<Player> comparer) =>
        strategy.Sort(_players.GetAll(), comparer);

    private (Player, GameRecord) GetOrCreateRecord(int playerId, int gameId)
    {
        var player = FindById(playerId) ?? throw PlayerNotFound(playerId);
        if (_games.GetById(gameId) == null)
            throw new EntityNotFoundException($"No game with Id {gameId}. Use option 6 to see the game list.");

        var record = player.Records.FirstOrDefault(r => r.GameId == gameId);
        if (record == null)
        {
            record = new GameRecord { GameId = gameId };
            player.Records.Add(record);
        }
        return (player, record);
    }

    private static EntityNotFoundException PlayerNotFound(int id) =>
        new($"No player with Id {id}. Use option 2 to see the player list.");

    /// <summary>Returns what is wrong with a username, or null when it is acceptable.</summary>
    private static string? UsernameProblem(string username)
    {
        if (username.Length == 0)
            return "Username cannot be empty. Write at least 4 characters (letters, digits or _).";
        if (username.Length < 4)
            return $"Username '{username}' is too short ({username.Length} character(s)). " +
                   "Write at least 4 characters - add more letters, digits or _.";
        if (username.Length > 20)
            return $"Username is too long ({username.Length} characters). Use 4 to 20 characters.";

        var bad = username.Where(c => !(char.IsAsciiLetterOrDigit(c) || c == '_')).Distinct().ToList();
        if (bad.Count > 0)
            return "Username can only contain letters, digits and underscore (_). Remove: " +
                   string.Join(" ", bad.Select(c => c == ' ' ? "(space)" : $"'{c}'"));
        return null;
    }

    private void ThrowIfUsernameTaken(string username, int exceptId)
    {
        var other = SearchAlgorithms.LinearSearchByUsername(_players.GetAll(), username);
        if (other != null && other.Id != exceptId)
            throw new DuplicateEntityException($"Username '{username}' is already used by player #{other.Id}.");
    }

    private static void ValidateStats(double hours, int score, double maxHours, string what)
    {
        if (!double.IsFinite(hours) || hours < 0 || hours > maxHours)
            throw new ValidationException($"Hours must be between 0 and {maxHours:0} {what} (you entered {hours:0.##}).");
        if (score < 0)
            throw new ValidationException($"Score cannot be negative (you entered {score}).");
    }
}