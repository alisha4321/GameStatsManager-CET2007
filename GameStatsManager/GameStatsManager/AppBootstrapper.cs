using GameStatsManager.Algorithms;
using GameStatsManager.Exceptions;
using GameStatsManager.Logging;
using GameStatsManager.Models;
using GameStatsManager.Persistence;
using GameStatsManager.Services;
using GameStatsManager.UI;

namespace GameStatsManager;

/// <summary>Composition root: wires every dependency together (constructor injection).</summary>
public static class AppBootstrapper
{
    /// <summary>Starts the application. Returns 0 on a normal exit, 1 if the data files cannot be read.</summary>
    public static int Run()
    {
        try
        {
            CreateMenu().Run();
            return 0;
        }
        catch (PersistenceException ex)
        {
            // Starting with empty data here could overwrite good data later, so stop instead.
            Console.WriteLine($"\n[!] {ex.Message}");
            Console.WriteLine("The program cannot continue safely, so nothing was changed.");
            FileLogger.Instance.Error("Startup failed", ex);
            return 1;
        }
    }

    public static ConsoleMenu CreateMenu()
    {
        string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        var logger = FileLogger.Instance;
        logger.Configure(Path.Combine(dataDir, "activity.txt"));

        var playerRepo = new JsonRepository<Player>(Path.Combine(dataDir, "players.json"), logger, DataValidators.ForPlayer);
        var gameRepo = new JsonRepository<Game>(Path.Combine(dataDir, "games.json"), logger, DataValidators.ForGame);
        playerRepo.Load();
        gameRepo.Load();
        if (playerRepo.LoadMessage != null) Console.WriteLine($"[!] {playerRepo.LoadMessage}");
        if (gameRepo.LoadMessage != null) Console.WriteLine($"[!] {gameRepo.LoadMessage}");

        var games = new GameService(gameRepo, playerRepo, logger);
        var players = new PlayerService(playerRepo, gameRepo, logger);
        var reports = new ReportService(players, games, new BuiltInSortStrategy(), logger);
        return new ConsoleMenu(players, games, reports, logger, Path.Combine(dataDir, "Reports"));
    }
}
