using GameStatsManager.Exceptions;
using GameStatsManager.Models;
using Xunit;

namespace GameStatsManager.Tests;

public class GameServiceTests
{
    // TestData.CreateServices() already contains game #1 "Star Runner" (Platformer).

    [Fact]
    public void AddGame_Valid_GetsNextId()
    {
        var (_, games) = TestData.CreateServices();

        var g = games.AddGame("Turbo Karts", "Racing");

        Assert.Equal(2, g.Id);
        Assert.Equal(2, games.GetAll().Count);
    }

    [Fact]
    public void AddGame_DuplicateTitle_ThrowsAndNamesExistingGame()
    {
        var (_, games) = TestData.CreateServices();

        var ex = Assert.Throws<DuplicateEntityException>(() => games.AddGame("star runner", "RPG"));

        Assert.Contains("Id 1", ex.Message);
    }

    [Theory]
    [InlineData("", "RPG")]
    [InlineData("Good Title", "")]
    [InlineData("This game title is much longer than fifty characters in total", "RPG")]
    [InlineData("Good Title", "A genre name that is definitely longer than thirty characters")]
    public void AddGame_InvalidTitleOrGenre_Throws(string title, string genre)
    {
        var (_, games) = TestData.CreateServices();

        Assert.Throws<ValidationException>(() => games.AddGame(title, genre));
    }

    [Fact]
    public void UpdateGame_ChangesTitleAndGenre()
    {
        var (_, games) = TestData.CreateServices();

        var g = games.UpdateGame(1, "Star Runner 2", "Arcade");

        Assert.Equal("Star Runner 2", g.Title);
        Assert.Equal("Arcade", g.Genre);
        Assert.Same(g, games.FindById(1));
    }

    [Fact]
    public void UpdateGame_BlankValuesKeepTheCurrentOnes()
    {
        var (_, games) = TestData.CreateServices();

        var g = games.UpdateGame(1, "", "Arcade");

        Assert.Equal("Star Runner", g.Title);
        Assert.Equal("Arcade", g.Genre);
    }

    [Fact]
    public void UpdateGame_TitleOfAnotherGame_ThrowsDuplicate()
    {
        var (_, games) = TestData.CreateServices();
        var other = games.AddGame("Turbo Karts", "Racing");

        Assert.Throws<DuplicateEntityException>(() => games.UpdateGame(other.Id, "STAR RUNNER", null));
    }

    [Fact]
    public void UpdateGame_NothingChanged_Throws()
    {
        var (_, games) = TestData.CreateServices();

        var ex = Assert.Throws<ValidationException>(() => games.UpdateGame(1, "Star Runner", "Platformer"));

        Assert.Contains("Nothing to update", ex.Message);
    }

    [Fact]
    public void UpdateGame_UnknownId_ThrowsNotFound()
    {
        var (_, games) = TestData.CreateServices();

        Assert.Throws<EntityNotFoundException>(() => games.UpdateGame(42, "X", "Y"));
    }

    [Fact]
    public void DeleteGame_RemovesGame_AndOnlyThePlayersStatsForThatGame()
    {
        var (players, games) = TestData.CreateServices();
        games.AddGame("Turbo Karts", "Racing");
        var alice = players.AddPlayer("Alice_01", "Standard");
        var bob = players.AddPlayer("Bob_99", "Standard");
        players.RecordSession(alice.Id, 1, 2, 100);
        players.RecordSession(alice.Id, 2, 3, 200);
        players.RecordSession(bob.Id, 1, 4, 300);

        var (deleted, removed) = games.DeleteGame(1);

        Assert.Equal("Star Runner", deleted.Title);
        Assert.Equal(2, removed);                    // Alice's and Bob's records for game 1
        Assert.Null(games.FindById(1));
        Assert.Single(alice.Records);                // her Turbo Karts record is kept
        Assert.Equal(2, alice.Records[0].GameId);
        Assert.Empty(bob.Records);
    }

    [Fact]
    public void DeleteGame_UnknownId_ThrowsNotFound_WithHelpfulMessage()
    {
        var (_, games) = TestData.CreateServices();

        var ex = Assert.Throws<EntityNotFoundException>(() => games.DeleteGame(9));

        Assert.Contains("No game with Id 9", ex.Message);
    }

    [Fact]
    public void CountRecordsForGame_CountsPlayersWithStats()
    {
        var (players, games) = TestData.CreateServices();
        var alice = players.AddPlayer("Alice_01", "Standard");
        players.AddPlayer("Bob_99", "Standard");
        players.RecordSession(alice.Id, 1, 1, 1);

        Assert.Equal(1, games.CountRecordsForGame(1));
        Assert.Equal(0, games.CountRecordsForGame(2));
    }

    // ---------- checks used while typing ----------

    [Fact]
    public void CheckTitle_DuplicateIsRejected_ButTheGamesOwnTitleIsAllowedWithExceptId()
    {
        var (_, games) = TestData.CreateServices();

        Assert.Throws<DuplicateEntityException>(() => games.CheckTitle("STAR RUNNER"));
        games.CheckTitle("star runner", exceptId: 1); // same game: fine
    }

    [Fact]
    public void CheckTitleAndGenre_TooLongOrEmpty_AreRejectedWithClearMessages()
    {
        var (_, games) = TestData.CreateServices();

        Assert.Contains("too long", Assert.Throws<ValidationException>(() => games.CheckTitle(new string('t', 51))).Message);
        Assert.Contains("cannot be empty", Assert.Throws<ValidationException>(() => games.CheckTitle("  ")).Message);
        Assert.Contains("too long", Assert.Throws<ValidationException>(() => games.CheckGenre(new string('g', 31))).Message);
        games.CheckGenre("RPG"); // must not throw
    }

    // ---------- game names shown in the players table ----------

    [Fact]
    public void GetTitlesFor_ListsTheGamesAPlayerPlays_InOrderPlayed()
    {
        var (players, games) = TestData.CreateServices();
        games.AddGame("Turbo Karts", "Racing");
        var alice = players.AddPlayer("Alice_01", "Standard");
        players.RecordSession(alice.Id, 2, 1, 10);
        players.RecordSession(alice.Id, 1, 1, 10);

        Assert.Equal(new[] { "Turbo Karts", "Star Runner" }, games.GetTitlesFor(alice));
    }

    [Fact]
    public void GetTitlesFor_PlayerWithoutStats_IsEmpty()
    {
        var (players, games) = TestData.CreateServices();
        var bob = players.AddPlayer("Bob_99", "Standard");

        Assert.Empty(games.GetTitlesFor(bob));
    }

    [Fact]
    public void GetTitlesFor_UnknownGameId_ShowsAPlaceholderInsteadOfCrashing()
    {
        var (_, games) = TestData.CreateServices();
        var p = TestData.MakePlayer(1, "Ghost_1", 1, 1); // has a record for game id 1
        p.Records[0].GameId = 77;                        // a game that no longer exists

        Assert.Equal(new[] { "Game #77" }, games.GetTitlesFor(p));
    }

    // ---------- overall best score with its game ----------

    [Fact]
    public void DescribeBestScore_ShowsTheScoreAndTheGameItCameFrom()
    {
        var (players, games) = TestData.CreateServices();
        games.AddGame("FIFA", "Sports");
        var p = players.AddPlayer("Alice_01", "Standard");
        players.Seed(p.Id, 1, 1, 5000);
        players.Seed(p.Id, 2, 1, 8000);

        Assert.Equal("8,000 (FIFA)", games.DescribeBestScore(p));
        Assert.Equal("FIFA", games.GetTitle(p.BestScoreRecord!.GameId));
    }

    [Fact]
    public void DescribeBestScore_WhenTwoGamesTie_UsesTheGamePlayedFirst()
    {
        var (players, games) = TestData.CreateServices();
        games.AddGame("FIFA", "Sports");
        var p = players.AddPlayer("Alice_01", "Standard");
        players.Seed(p.Id, 2, 1, 700);   // FIFA first
        players.Seed(p.Id, 1, 1, 700);

        Assert.Equal("700 (FIFA)", games.DescribeBestScore(p));
    }

    [Fact]
    public void DescribeBestScore_NoScoreYet_IsJustZero()
    {
        var (players, games) = TestData.CreateServices();
        var noStats = players.AddPlayer("Alice_01", "Standard");
        var zeroScore = players.AddPlayer("Bob_99", "Standard");
        players.Seed(zeroScore.Id, 1, 2, 0);

        Assert.Equal("0", games.DescribeBestScore(noStats));
        Assert.Equal("0", games.DescribeBestScore(zeroScore));
    }

    [Fact]
    public void GetTitle_UnknownGame_ShowsAPlaceholder()
    {
        var (_, games) = TestData.CreateServices();

        Assert.Equal("Star Runner", games.GetTitle(1));
        Assert.Equal("Game #99", games.GetTitle(99));
    }
}
