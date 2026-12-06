using Scoresheets.Core.Games.Take5;
using Scoresheets.Core.Models;
using Scoresheets.Core.Services;
using static Scoresheets.Core.Tests.TestHelpers;

namespace Scoresheets.Core.Tests;

public class Take5DeckTests
{
    [Fact]
    public void DeckHas171BullHeads() => Assert.Equal(171, Enumerable.Range(1, Deck.Cards).Sum(Deck.BullHeads));

    [Theory]
    [InlineData(55, 7)] [InlineData(11, 5)] [InlineData(99, 5)] [InlineData(10, 3)] [InlineData(100, 3)]
    [InlineData(5, 2)] [InlineData(85, 2)] [InlineData(1, 1)] [InlineData(104, 1)]
    public void BullHeadsPerCard(int card, int heads) => Assert.Equal(heads, Deck.BullHeads(card));

    [Fact]
    public void CardsOutsideTheDeckAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Deck.BullHeads(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Deck.BullHeads(105));
    }
}

public class Take5EngineTests
{
    private static readonly Take5Game Def = new();
    private static readonly Player A = new() { Name = "A" }, B = new() { Name = "B" }, C = new() { Name = "C" };

    private static Game New(int limit = 66) => GameEngine.NewGame(Def, [A, B], new GameSettings { TargetScore = limit });

    [Fact]
    public void DefaultLimitIs66() => Assert.Equal(66, Def.DefaultSettings().TargetScore);

    [Fact]
    public void EndsAfterTheRoundSomeoneReaches66AndLowestWins()
    {
        var g = New();
        GameEngine.AddRound(g, S((A, 30), (B, 10)));
        GameEngine.AddRound(g, S((A, 30), (B, 20)));
        Assert.False(GameEngine.IsFinished(g));
        Assert.Empty(GameEngine.Winners(g));
        GameEngine.AddRound(g, S((A, 10), (B, 5)));
        Assert.True(GameEngine.IsFinished(g)); // 70 vs 35
        Assert.Equal(B, Assert.Single(GameEngine.Winners(g)));
        Assert.NotNull(g.FinishedAt);
    }

    [Theory]
    [InlineData(50, 1)] [InlineData(66, 2)] [InlineData(100, 2)]
    public void OtherLimitsEndTheGameThere(int limit, int roundsToFinish)
    {
        var g = New(limit);
        GameEngine.AddRound(g, S((A, 50), (B, 0)));
        Assert.Equal(roundsToFinish == 1, GameEngine.IsFinished(g));
        GameEngine.AddRound(g, S((A, 50), (B, 0)));
        Assert.True(GameEngine.IsFinished(g));
        Assert.Equal(B, Assert.Single(GameEngine.Winners(g)));
    }

    [Fact]
    public void TieForLowestIsASharedWin()
    {
        var g = Play(Def, [A, B, C], [66, 10, 10]);
        Assert.Equal([B, C], GameEngine.Winners(g));
    }

    [Fact]
    public void RankingIsAscending()
    {
        var g = New();
        GameEngine.AddRound(g, S((A, 20), (B, 5)));
        Assert.Equal([(B, 5), (A, 20)], GameEngine.Ranking(g));
    }

    [Fact]
    public void EditingRoundReopensGame()
    {
        var g = New();
        GameEngine.AddRound(g, S((A, 40), (B, 10)));
        GameEngine.AddRound(g, S((A, 30), (B, 10)));
        Assert.True(GameEngine.IsFinished(g));
        GameEngine.ReplaceRound(g, 2, S((A, 6), (B, 10)));
        Assert.False(GameEngine.IsFinished(g));
        Assert.Null(g.FinishedAt);
    }

    [Fact]
    public void RejectsMissingOrImpossibleScores()
    {
        var g = New();
        Assert.ThrowsAny<ArgumentException>(() => GameEngine.AddRound(g, S((A, 10))));
        Assert.ThrowsAny<ArgumentException>(() => GameEngine.AddRound(g, S((A, 172), (B, 0))));
        Assert.ThrowsAny<ArgumentException>(() => GameEngine.AddRound(g, S((A, -1), (B, 0))));
        Assert.ThrowsAny<ArgumentException>(() => GameEngine.AddRound(g, S((A, 100), (B, 72)))); // 172 in one round
        Assert.Equal("Round.TooMany", GameEngine.Check(g, 1, new Dictionary<Guid, int[]> { [A.Id] = [100], [B.Id] = [72] })!.Key);
        Assert.Empty(g.Rounds);
        GameEngine.AddRound(g, S((A, 171), (B, 0)));
        Assert.Single(g.Rounds);
    }

    [Fact]
    public void PlayerCountIsChecked() =>
        Assert.ThrowsAny<ArgumentException>(() => GameEngine.NewGame(Def, [A]));
}

public class Take5StatsTests
{
    private static readonly Take5Game Def = new();
    private static readonly Player A = new() { Name = "A" }, B = new() { Name = "B" }, C = new() { Name = "C" };
    private static Game Play(params int[][] rounds) => TestHelpers.Play(Def, [A, B, C], rounds);
    private static List<string> Insights(Game g) => GameStats.Insights(g, Texts("take5")).Select(i => i.Title).ToList();

    [Fact]
    public void PlayerStatsAndColumns()
    {
        var g = Play([10, 0, 2], [3, 0, 2], [5, 6, 2]);
        var stats = GameStats.ForPlayers(g).ToDictionary(s => s.Player.Name);
        Assert.Equal(6, stats["A"].Average);
        Assert.Equal(10, stats["A"].Max);
        Assert.Equal(0, stats["C"].Spread);
        Assert.Equal(["10", "0"], Def.StatColumns.Select(c => c.Value(g, A.Id, Texts("take5"))));
        Assert.Equal("2", Def.StatColumns[1].Value(g, B.Id, Texts("take5"))); // clean rounds
    }

    [Fact]
    public void WorstOfRoundCleanPlayersAndRoundsUntilEnd()
    {
        var g = Play([5, 5, 1], [7, 3, 0]);
        var worst = GameStats.HighestOfRound(g, 1)!.Value;
        Assert.Equal([A, B], worst.Players);
        Assert.Equal(5, worst.Score);
        Assert.Null(GameStats.HighestOfRound(Play([0, 0, 0]), 1));
        Assert.Equal([C], GameStats.ZeroInRound(g, 2));
        Assert.Equal(9, GameStats.RoundsUntilEnd(g)); // A: 54 to go at 6 a round
        Assert.Null(GameStats.RoundsUntilEnd(Play([0, 0, 0])));
        Assert.Equal((A, 54), GameStats.ClosestToTarget(g));

        var insights = Insights(g);
        Assert.Contains("🐂 A took 7 this round", insights);
        Assert.Contains("✨ Clean round: C", insights);
        Assert.Contains("⏳ The game ends in about 9 rounds", insights);
    }

    [Fact]
    public void LeaderIsTheSoleLowest()
    {
        var g = Play([0, 10, 20], [20, 0, 0], [0, 5, 0], [5, 20, 0]); // A, B, B, C
        Assert.Equal([A.Id, B.Id, B.Id, C.Id], GameStats.Leaders(g));
        Assert.Equal((2, true), GameStats.LeadChanges(g));
        Assert.Null(GameStats.Leaders(Play([0, 0, 3]))[0]);
        Assert.Equal("🔀 New leader: C!", Insights(g)[0]);
    }

    [Fact]
    public void CleanStreakOnARollAndColdStreak()
    {
        var g = Play([1, 5, 10], [0, 0, 12], [1, 0, 11]);
        var insights = Insights(g);
        Assert.Contains("✨ B: 2 clean rounds in a row", insights);
        Assert.Contains("🍀 A is on a roll: only 2 in the last 3 rounds", insights);
        Assert.Contains("🥶 C is having a rough time: 33 in the last 3 rounds", insights);
        Assert.DoesNotContain(Insights(Play([1, 1, 10], [1, 1, 12], [1, 1, 5])), i => i.StartsWith("🍀")); // tie for lowest
    }

    [Fact]
    public void WinChancesAddUpAndFavourTheLowest()
    {
        var g = Play([3, 6, 8], [5, 4, 9], [2, 6, 7]);
        var c = GameStats.WinChances(g);
        Assert.Equal(1, c.Values.Sum(), 6);
        Assert.True(c[A.Id] > 0.5);
        Assert.True(c[B.Id] > c[C.Id]);
        Assert.Equal(c, GameStats.WinChances(g));
    }

    [Fact]
    public void FinishedGameHasMarginDecidingRoundAndAwards()
    {
        var g = Play([0, 0, 20], [10, 0, 10], [15, 0, 5], [20, 25, 0], [22, 30, 0]); // A 67, B 55, C 35
        Assert.Equal(C, Assert.Single(GameEngine.Winners(g)));
        Assert.Equal(20, GameStats.Margin(g));
        Assert.Equal(5, GameStats.DecidingRound(g));

        var awards = AwardsByKind(g);
        Assert.Equal((B, "30 heads in round 5"), (awards["Magnet"].Player, awards["Magnet"].Detail));
        Assert.Equal((B, "3 clean rounds"), (awards["CleanSheet"].Player, awards["CleanSheet"].Detail));
        Assert.Equal((C, "was 35 heads behind"), (awards["Comeback"].Player, awards["Comeback"].Detail));
        Assert.Equal((C, "worst after round 3, finished #1"), (awards["SlowStarter"].Player, awards["SlowStarter"].Detail));
        Assert.False(awards.ContainsKey("Steady"));
    }

    [Fact]
    public void NoAwardWithoutAClearStandout()
    {
        var g = Play([30, 30, 0], [0, 0, 30], [36, 36, 36]); // everyone 66: a three-way shared win
        Assert.Equal(3, GameEngine.Winners(g).Count);
        var awards = AwardsByKind(g);
        Assert.False(awards.ContainsKey("Magnet"));     // 36 in one round, by all three
        Assert.False(awards.ContainsKey("CleanSheet")); // one clean round each
        Assert.Null(GameStats.Margin(g));
    }
}
