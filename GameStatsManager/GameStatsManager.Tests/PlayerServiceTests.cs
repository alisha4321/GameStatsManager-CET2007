using GameStatsManager.Exceptions;
using GameStatsManager.Models;
using GameStatsManager.Services;
using Xunit;

namespace GameStatsManager.Tests;

public class PlayerServiceTests
{
    [Fact]
    public void AddPlayer_ValidInput_AssignsIdAndCorrectSubclass()
    {
        var (players, _) = TestData.CreateServices();

        var p = players.AddPlayer("Alice_01", "Premium");

        Assert.Equal(1, p.Id);
        Assert.IsType<PremiumPlayer>(p);
        Assert.Single(players.GetAll());
    }

    [Fact]
    public void AddPlayer_DuplicateUsernameIgnoringCase_Throws()
    {
        var (players, _) = TestData.CreateServices();
        players.AddPlayer("Alice_01", "Standard");

        Assert.Throws<DuplicateEntityException>(() => players.AddPlayer("ALICE_01", "Standard"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("has space")]
    [InlineData("bad!name")]
    [InlineData("thisusernameiswaytoolongtobevalid")]
    public void AddPlayer_InvalidUsername_Throws(string name)
    {
        var (players, _) = TestData.CreateServices();

        Assert.Throws<ValidationException>(() => players.AddPlayer(name, "Standard"));
    }

    [Fact]
    public void RecordSession_AccumulatesHours_AndKeepsHighestScore()
    {
        var (players, _) = TestData.CreateServices();
        var p = players.AddPlayer("Bob_99", "Standard");

        players.RecordSession(p.Id, 1, 2.5, 1000);
        var rec = players.RecordSession(p.Id, 1, 1.5, 400); // lower score must not replace best

        Assert.Equal(4.0, rec.HoursPlayed);
        Assert.Equal(1000, rec.HighScore);
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(25, 10)]
    [InlineData(1, -5)]
    public void RecordSession_InvalidNumbers_Throws(double hours, int score)
    {
        var (players, _) = TestData.CreateServices();
        var p = players.AddPlayer("Bob_99", "Standard");

        Assert.Throws<ValidationException>(() => players.RecordSession(p.Id, 1, hours, score));
    }

    [Fact]
    public void RecordSession_UnknownPlayerOrGame_ThrowsNotFound()
    {
        var (players, _) = TestData.CreateServices();
        var p = players.AddPlayer("Bob_99", "Standard");

        Assert.Throws<EntityNotFoundException>(() => players.RecordSession(999, 1, 1, 1));
        Assert.Throws<EntityNotFoundException>(() => players.RecordSession(p.Id, 999, 1, 1));
    }

    [Fact]
    public void FindById_And_FindByUsername_ReturnSamePlayer()
    {
        var (players, _) = TestData.CreateServices();
        players.AddPlayer("Alice_01", "Standard");
        var bob = players.AddPlayer("Bob_99", "Premium");

        Assert.Same(bob, players.FindById(2));
        Assert.Same(bob, players.FindByUsername("bob_99"));
        Assert.Null(players.FindById(42));
    }

    [Fact]
    public void Polymorphism_EachSubclassReportsItsOwnTier()
    {
        Player standard = new StandardPlayer();
        Player premium = new PremiumPlayer();

        Assert.Equal("Standard", standard.GetTier());
        Assert.Equal("Premium", premium.GetTier());
    }

    [Fact]
    public void Badge_IsTheSameForBothTiers_ForTheSameStats()
    {
        var standard = new StandardPlayer();
        var premium = new PremiumPlayer();
        foreach (var p in new Player[] { standard, premium })
            p.Records.Add(new GameRecord { GameId = 1, HoursPlayed = 12, HighScore = 1500 });

        Assert.Equal("Silver", standard.GetBadge());
        Assert.Equal("Silver", premium.GetBadge());
    }

    [Fact]
    public void Badge_UsesTotalHoursAcrossGames_AndTheBestScoreOfAnySingleGame()
    {
        var (players, games) = TestData.CreateServices();
        games.AddGame("Turbo Karts", "Racing");
        var p = players.AddPlayer("Alice_01", "Standard");
        players.RecordSession(p.Id, 1, 6, 600);   // 6 h, 600 points
        players.RecordSession(p.Id, 2, 5, 600);   // 11 h in total, but no single game has 1,000 points
        Assert.Equal(600, p.BestScore);
        Assert.Equal("Rookie", p.GetBadge());

        players.RecordSession(p.Id, 2, 1, 1200);  // now one game reaches 1,000+

        Assert.Equal(1200, p.BestScore);
        Assert.Equal("Silver", p.GetBadge());
    }

    [Fact]
    public void BestScore_IsTheHighestScoreOfAnyGame_AndALowerScoreNeverReplacesIt()
    {
        var (players, games) = TestData.CreateServices();
        games.AddGame("Turbo Karts", "Racing");
        var p = players.AddPlayer("Alice_01", "Standard");
        players.RecordSession(p.Id, 1, 1, 3000);
        players.RecordSession(p.Id, 1, 1, 1000);  // lower score in the same game: ignored
        players.RecordSession(p.Id, 2, 1, 2000);

        Assert.Equal(3000, p.BestScore);
    }

    // ---------- update / delete player ----------

    [Fact]
    public void UpdatePlayer_Rename_ChangesUsername()
    {
        var (players, _) = TestData.CreateServices();
        var p = players.AddPlayer("Alice_01", "Standard");

        var updated = players.UpdatePlayer(p.Id, "Alice_02", null);

        Assert.Equal("Alice_02", updated.Username);
        Assert.Same(updated, players.FindByUsername("alice_02"));
    }

    [Fact]
    public void UpdatePlayer_RenameToAnotherPlayersName_ThrowsDuplicate()
    {
        var (players, _) = TestData.CreateServices();
        players.AddPlayer("Alice_01", "Standard");
        var bob = players.AddPlayer("Bob_99", "Standard");

        var ex = Assert.Throws<DuplicateEntityException>(() => players.UpdatePlayer(bob.Id, "ALICE_01", null));
        Assert.Contains("player #1", ex.Message);
    }

    [Fact]
    public void UpdatePlayer_ChangingOnlyTheLetterCaseOfOwnName_IsAllowed()
    {
        var (players, _) = TestData.CreateServices();
        var p = players.AddPlayer("Alice_01", "Standard");

        var updated = players.UpdatePlayer(p.Id, "ALICE_01", null);

        Assert.Equal("ALICE_01", updated.Username);
    }

    [Fact]
    public void UpdatePlayer_ChangeTier_SwapsSubclass_AndKeepsIdAndStats()
    {
        var (players, _) = TestData.CreateServices();
        var p = players.AddPlayer("Alice_01", "Standard");
        players.RecordSession(p.Id, 1, 3, 500);

        var updated = players.UpdatePlayer(p.Id, null, "Premium");

        Assert.IsType<PremiumPlayer>(updated);
        Assert.Equal(p.Id, updated.Id);
        Assert.Equal(3, updated.TotalHours);
        Assert.Equal(500, updated.BestScore);
        Assert.Single(players.GetAll());
        Assert.IsType<PremiumPlayer>(players.FindById(p.Id));
    }

    [Fact]
    public void UpdatePlayer_NothingChanged_Throws()
    {
        var (players, _) = TestData.CreateServices();
        var p = players.AddPlayer("Alice_01", "Standard");

        var ex = Assert.Throws<ValidationException>(() => players.UpdatePlayer(p.Id, "Alice_01", "Standard"));
        Assert.Contains("Nothing to update", ex.Message);
    }

    [Fact]
    public void UpdatePlayer_UnknownPlayerOrBadTier_Throws()
    {
        var (players, _) = TestData.CreateServices();
        var p = players.AddPlayer("Alice_01", "Standard");

        Assert.Throws<EntityNotFoundException>(() => players.UpdatePlayer(99, "Whoever", null));
        Assert.Throws<ValidationException>(() => players.UpdatePlayer(p.Id, null, "Gold"));
        Assert.Throws<ValidationException>(() => players.UpdatePlayer(p.Id, "no", null));
    }

    [Fact]
    public void DeletePlayer_RemovesPlayerAndTheirStats()
    {
        var (players, _) = TestData.CreateServices();
        var alice = players.AddPlayer("Alice_01", "Standard");
        players.AddPlayer("Bob_99", "Standard");
        players.RecordSession(alice.Id, 1, 2, 100);

        var removed = players.DeletePlayer(alice.Id);

        Assert.Same(alice, removed);
        Assert.Single(players.GetAll());
        Assert.Null(players.FindById(alice.Id));
        Assert.Null(players.FindByUsername("Alice_01"));
    }

    [Fact]
    public void DeletePlayer_UnknownId_ThrowsNotFound_WithHelpfulMessage()
    {
        var (players, _) = TestData.CreateServices();

        var ex = Assert.Throws<EntityNotFoundException>(() => players.DeletePlayer(5));
        Assert.Contains("No player with Id 5", ex.Message);
    }

    [Fact]
    public void DeletePlayer_ThenAddNewPlayer_ReusesNoDuplicateIds()
    {
        var (players, _) = TestData.CreateServices();
        players.AddPlayer("Alice_01", "Standard");
        var bob = players.AddPlayer("Bob_99", "Standard");
        players.DeletePlayer(bob.Id);

        var carol = players.AddPlayer("Carol_7", "Standard");

        Assert.Equal(2, carol.Id);
        Assert.Equal(2, players.GetAll().Select(x => x.Id).Distinct().Count());
    }

    // ---------- clearer error messages ----------

    [Theory]
    [InlineData("ab", "too short")]
    [InlineData("this_username_is_far_too_long", "too long")]
    [InlineData("has space", "(space)")]
    [InlineData("bad!name", "'!'")]
    [InlineData("", "cannot be empty")]
    public void AddPlayer_InvalidUsername_MessageSaysWhatIsWrong(string name, string expectedPart)
    {
        var (players, _) = TestData.CreateServices();

        var ex = Assert.Throws<ValidationException>(() => players.AddPlayer(name, "Standard"));

        Assert.Contains(expectedPart, ex.Message);
    }

    [Fact]
    public void AddPlayer_DuplicateUsername_MessageNamesTheExistingPlayer()
    {
        var (players, _) = TestData.CreateServices();
        players.AddPlayer("Alice_01", "Standard");

        var ex = Assert.Throws<DuplicateEntityException>(() => players.AddPlayer("alice_01", "Standard"));

        Assert.Contains("player #1", ex.Message);
    }

    [Fact]
    public void RecordSession_InvalidHours_MessageShowsLimitAndEnteredValue()
    {
        var (players, _) = TestData.CreateServices();
        var p = players.AddPlayer("Bob_99", "Standard");

        var ex = Assert.Throws<ValidationException>(() => players.RecordSession(p.Id, 1, 30, 10));

        Assert.Contains("between 0 and 24", ex.Message);
        Assert.Contains("you entered 30", ex.Message);
    }

    [Fact]
    public void BestScoreRecord_PointsAtTheGameWithTheHighestScore()
    {
        var (players, games) = TestData.CreateServices();
        games.AddGame("FIFA", "Sports");
        var p = players.AddPlayer("Alice_01", "Standard");
        Assert.Null(p.BestScoreRecord);

        players.RecordSession(p.Id, 1, 1, 3000);
        players.RecordSession(p.Id, 2, 1, 9000);

        Assert.Equal(2, p.BestScoreRecord!.GameId);
        Assert.Equal(9000, p.BestScore);
    }

    // ---------- option 10: overwrite an EXISTING game record ----------

    [Fact]
    public void OverwriteStats_ReplacesTheHoursAndScoreOfAnExistingRecord()
    {
        var (players, _) = TestData.CreateServices();
        var p = players.AddPlayer("Alice_01", "Standard");
        players.RecordSession(p.Id, 1, 5, 900);

        var rec = players.OverwriteStats(p.Id, 1, 2, 300);

        Assert.Equal(2, rec.HoursPlayed);
        Assert.Equal(300, rec.HighScore);
        Assert.Equal(300, p.BestScore);      // lower than before: the overall best follows the overwritten value
        Assert.Single(p.Records);            // the same record was changed, not a second one added
    }

    [Fact]
    public void OverwriteStats_AllowsMoreThan24Hours_ButRejectsAbsurdValues()
    {
        var (players, _) = TestData.CreateServices();
        var p = players.AddPlayer("Bob_99", "Standard");
        players.RecordSession(p.Id, 1, 1, 1);

        var rec = players.OverwriteStats(p.Id, 1, 500, 10);

        Assert.Equal(500, rec.HoursPlayed);
        Assert.Throws<ValidationException>(() => players.OverwriteStats(p.Id, 1, 100001, 10));
        Assert.Throws<ValidationException>(() => players.OverwriteStats(p.Id, 1, double.NaN, 10));
        Assert.Throws<ValidationException>(() => players.OverwriteStats(p.Id, 1, 5, -1));
        Assert.Equal(500, p.Records[0].HoursPlayed);   // the rejected values changed nothing
    }

    [Fact]
    public void OverwriteStats_ForAGameWithoutARecord_DoesNotCreateOne_AndPointsToRecordPlaySession()
    {
        var (players, games) = TestData.CreateServices();
        games.AddGame("FIFA", "Sports");                 // exists in the library...
        var p = players.AddPlayer("Alice_01", "Standard");
        players.RecordSession(p.Id, 1, 1, 100);          // ...but Alice has only played game 1

        var ex = Assert.Throws<EntityNotFoundException>(() => players.OverwriteStats(p.Id, 2, 3.5, 700));

        Assert.Equal("No existing statistics found for this game. Use Record Play Session to add it.", ex.Message);
        Assert.Equal(PlayerService.NoStatsMessage, ex.Message);
        Assert.Single(p.Records);                        // nothing was created
        Assert.Equal(1, p.TotalHours);
    }

    [Fact]
    public void OverwriteStats_PlayerWithNoRecordsAtAll_IsAlsoRefused()
    {
        var (players, _) = TestData.CreateServices();
        var p = players.AddPlayer("Alice_01", "Standard");

        Assert.Throws<EntityNotFoundException>(() => players.OverwriteStats(p.Id, 1, 1, 1));
        Assert.Empty(p.Records);
    }

    [Fact]
    public void OverwriteStats_UnknownGameOrPlayer_ChangesNothing()
    {
        var (players, _) = TestData.CreateServices();
        var p = players.AddPlayer("Alice_01", "Standard");
        players.RecordSession(p.Id, 1, 2, 100);

        var noGame = Assert.Throws<EntityNotFoundException>(() => players.OverwriteStats(p.Id, 99, 1, 1));
        Assert.Contains("No game with Id 99", noGame.Message);
        Assert.Throws<EntityNotFoundException>(() => players.OverwriteStats(99, 1, 1, 1));
        Assert.Equal(2, p.TotalHours);
        Assert.Equal(100, p.BestScore);
    }

    [Fact]
    public void RecordSession_StillCreatesTheFirstRecord_ForANewGame()
    {
        var (players, games) = TestData.CreateServices();
        games.AddGame("FIFA", "Sports");
        var p = players.AddPlayer("Alice_01", "Standard");

        players.RecordSession(p.Id, 2, 1.5, 700);        // this is how a record is added

        Assert.Single(p.Records);
        Assert.Equal(700, p.BestScore);
    }

    // ---------- username rules: 4 to 20 characters, checked as soon as it is typed ----------

    [Theory]
    [InlineData("abc")]
    [InlineData("ali")]
    public void CheckUsername_ThreeCharacters_IsNowTooShort(string name)
    {
        var (players, _) = TestData.CreateServices();

        var ex = Assert.Throws<ValidationException>(() => players.CheckUsername(name));

        Assert.Contains("too short", ex.Message);
        Assert.Contains("at least 4", ex.Message);
    }

    [Theory]
    [InlineData("abcd")]
    [InlineData("a_b1")]
    [InlineData("12345678901234567890")]
    public void CheckUsername_FourToTwentyCharacters_IsAccepted(string name)
    {
        var (players, _) = TestData.CreateServices();

        players.CheckUsername(name); // must not throw

        Assert.Equal(name, players.AddPlayer(name, "Standard").Username);
    }

    [Fact]
    public void CheckUsername_TwentyOneCharacters_IsTooLong()
    {
        var (players, _) = TestData.CreateServices();

        var ex = Assert.Throws<ValidationException>(() => players.CheckUsername(new string('a', 21)));

        Assert.Contains("too long", ex.Message);
    }

    [Fact]
    public void CheckUsername_Taken_ThrowsDuplicate_ButOwnNameIsAllowedWithExceptId()
    {
        var (players, _) = TestData.CreateServices();
        var alice = players.AddPlayer("Alice_01", "Standard");

        Assert.Throws<DuplicateEntityException>(() => players.CheckUsername("alice_01"));
        players.CheckUsername("alice_01", exceptId: alice.Id); // her own name: fine
    }

    [Theory]
    [InlineData("1")]
    [InlineData("2")]
    [InlineData("Standard")]
    [InlineData("premium")]
    public void CheckTier_ValidAnswers_AreAccepted(string tier)
    {
        var (players, _) = TestData.CreateServices();

        players.CheckTier(tier); // must not throw
    }

    [Theory]
    [InlineData("")]
    [InlineData("3")]
    [InlineData("gold")]
    public void CheckTier_InvalidAnswers_ThrowWithAClearMessage(string tier)
    {
        var (players, _) = TestData.CreateServices();

        var ex = Assert.Throws<ValidationException>(() => players.CheckTier(tier));

        Assert.Contains("Enter 1 (Standard) or 2 (Premium)", ex.Message);
    }

    // ---------- option 10: overwrite really overwrites ----------

}
