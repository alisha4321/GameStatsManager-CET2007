using GameStatsManager.Exceptions;
using GameStatsManager.Interfaces;
using GameStatsManager.Models;

namespace GameStatsManager.Services;

/// <summary>Manages the game library (add, update, delete).</summary>
public class GameService
{
    private readonly IRepository<Game> _games;
    private readonly IRepository<Player> _players;
    private readonly IAppLogger _logger;

    public GameService(IRepository<Game> games, IRepository<Player> players, IAppLogger logger)
    {
        _games = games;
        _players = players;
        _logger = logger;
    }

    public IReadOnlyList<Game> GetAll() => _games.GetAll();

    public Game? FindById(int id) => _games.GetById(id);

    public Game AddGame(string title, string genre)
    {
        title = (title ?? "").Trim();
        genre = (genre ?? "").Trim();
        ThrowIfInvalid(TitleProblem(title) ?? GenreProblem(genre));
        ThrowIfTitleTaken(title, exceptId: 0);

        var game = new Game { Id = _games.NextId(), Title = title, Genre = genre };
        _games.Add(game);
        _games.Save();
        _logger.Info($"Game added: #{game.Id} '{game.Title}' ({game.Genre}).");
        return game;
    }

    /// <summary>Checks a title right away (length and duplicates). exceptId lets a game keep its own title.</summary>
    public void CheckTitle(string title, int exceptId = 0)
    {
        title = (title ?? "").Trim();
        ThrowIfInvalid(TitleProblem(title));
        ThrowIfTitleTaken(title, exceptId);
    }

    /// <summary>Checks a genre right away (length).</summary>
    public void CheckGenre(string genre) => ThrowIfInvalid(GenreProblem((genre ?? "").Trim()));

    /// <summary>Changes the title and/or genre. A blank value keeps the current one.</summary>
    public Game UpdateGame(int id, string? newTitle, string? newGenre)
    {
        var game = _games.GetById(id) ?? throw GameNotFound(id);
        string title = string.IsNullOrWhiteSpace(newTitle) ? game.Title : newTitle.Trim();
        string genre = string.IsNullOrWhiteSpace(newGenre) ? game.Genre : newGenre.Trim();

        if (title == game.Title && genre == game.Genre)
            throw new ValidationException("Nothing to update: the title and genre are the same as before.");

        ThrowIfInvalid(TitleProblem(title) ?? GenreProblem(genre));
        ThrowIfTitleTaken(title, exceptId: id);

        string before = $"'{game.Title}' ({game.Genre})";
        game.Title = title;
        game.Genre = genre;
        _games.Save();
        _logger.Info($"Game updated: #{id} {before} -> '{game.Title}' ({game.Genre}).");
        return game;
    }

    /// <summary>The title of a game, or "Game #id" if it no longer exists.</summary>
    public string GetTitle(int gameId) => _games.GetById(gameId)?.Title ?? $"Game #{gameId}";

    /// <summary>The titles of the games this player has stats for, in the order they were first played.</summary>
    public List<string> GetTitlesFor(Player player) =>
        player.Records.Select(r => GetTitle(r.GameId)).ToList();

    /// <summary>
    /// The overall best score with the game it came from, for example "8,000 (FIFA)".
    /// Shows just "0" when the player has no score yet.
    /// </summary>
    public string DescribeBestScore(Player player)
    {
        var best = player.BestScoreRecord;
        if (best == null || best.HighScore <= 0) return "0";
        return $"{best.HighScore.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} ({GetTitle(best.GameId)})";
    }

    /// <summary>How many players have stats recorded for this game.</summary>
    public int CountRecordsForGame(int id) =>
        _players.GetAll().Count(p => p.Records.Any(r => r.GameId == id));

    /// <summary>Deletes a game and the players' stats for it. Returns the game and how many stat records went with it.</summary>
    public (Game game, int recordsRemoved) DeleteGame(int id)
    {
        var game = _games.GetById(id) ?? throw GameNotFound(id);

        int removed = 0;
        foreach (var player in _players.GetAll())
            removed += player.Records.RemoveAll(r => r.GameId == id);
        if (removed > 0) _players.Save();

        _games.Remove(id);
        _games.Save();
        _logger.Info($"Game deleted: #{id} '{game.Title}' (also removed {removed} stats record(s)).");
        return (game, removed);
    }

    private static EntityNotFoundException GameNotFound(int id) =>
        new($"No game with Id {id}. Use option 6 to see the game list.");

    private static string? TitleProblem(string title) =>
        title.Length == 0 ? "Game title cannot be empty."
        : title.Length > 50 ? $"Game title is too long ({title.Length} characters). Use 1 to 50 characters."
        : null;

    private static string? GenreProblem(string genre) =>
        genre.Length == 0 ? "Genre cannot be empty."
        : genre.Length > 30 ? $"Genre is too long ({genre.Length} characters). Use 1 to 30 characters."
        : null;

    private static void ThrowIfInvalid(string? problem)
    {
        if (problem != null) throw new ValidationException(problem);
    }

    private void ThrowIfTitleTaken(string title, int exceptId)
    {
        var other = _games.GetAll().FirstOrDefault(g =>
            g.Id != exceptId && g.Title.Equals(title, StringComparison.OrdinalIgnoreCase));
        if (other != null)
            throw new DuplicateEntityException($"A game called '{other.Title}' already exists (Id {other.Id}).");
    }
}
