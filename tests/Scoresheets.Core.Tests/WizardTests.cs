using Scoresheets.Core.Games.Wizard;
using Scoresheets.Core.Models;
using Scoresheets.Core.Services;
using static Scoresheets.Core.Tests.TestHelpers;

namespace Scoresheets.Core.Tests;

public class WizardTests
{
    private static readonly WizardGame Def = new();
    private static readonly Player A = new() { Name = "A" }, B = new() { Name = "B" }, C = new() { Name = "C" };

    /// <summary>One round from (bid, tricks) per player A, B, C.</summary>
    private static Dictionary<Guid, int[]> R((int, int) a, (int, int) b, (int, int) c) =>
        new() { [A.Id] = [a.Item1, a.Item2], [B.Id] = [b.Item1, b.Item2], [C.Id] = [c.Item1, c.Item2] };

    private static Game New(params string[] options) =>
        GameEngine.NewGame(Def, [A, B, C], new GameSettings { Options = [.. options] });

    [Theory]
    [InlineData(0, 0, 20)]  // a bid of 0 that hits still earns 20
    [InlineData(2, 2, 40)]
    [InlineData(3, 1, -20)]
    [InlineData(0, 2, -20)]
    public void ScoreFormula(int bid, int tricks, int score) => Assert.Equal(score, WizardGame.ScoreFor(bid, tricks));

    [Theory]
    [InlineData(3, 20)] [InlineData(4, 15)] [InlineData(5, 12)] [InlineData(6, 10)]
    public void RoundsDependOnPlayers(int players, int rounds) =>
        Assert.Equal(rounds, ((Scoresheets.Core.Games.FixedRounds)Def.End).RoundsFor(players));

    [Fact]
    public void TricksMustAddUpToTheRoundNumber()
    {
        var g = New();
        Assert.Equal("Round.TricksTotal", GameEngine.Check(g, 1, R((1, 1), (0, 1), (0, 0)))!.Key); // 2 tricks in round 1
        Assert.Equal("Round.Invalid", GameEngine.Check(g, 1, R((2, 1), (0, 0), (0, 0)))!.Key);     // bid 2 with 1 card
        Assert.Null(GameEngine.Check(g, 1, R((1, 1), (0, 0), (0, 0))));
    }

    [Fact]
    public void HouseRuleBidsMayNotAddUp()
    {
        var even = new Dictionary<Guid, int> { [A.Id] = 1, [B.Id] = 1, [C.Id] = 0 };
        Assert.Null(Def.ValidatePending(New(), 2, even));
        Assert.Equal("Round.BidsEven", Def.ValidatePending(New(WizardGame.NoEvenBids), 2, even)!.Key);
    }

    [Fact]
    public void KeepsInputsAndScores()
    {
        var g = New();
        GameEngine.AddRound(g, R((1, 1), (0, 0), (1, 0)));
        Assert.Equal([1, 1], g.Rounds[0].Inputs[A.Id]);
        Assert.Equal(30, g.Rounds[0].Scores[A.Id]);
        Assert.Equal(20, g.Rounds[0].Scores[B.Id]);
        Assert.Equal(-10, g.Rounds[0].Scores[C.Id]);
    }

    [Fact]
    public void FinishesAfterTheLastRoundAndHighestWins()
    {
        var g = New();
        for (var n = 1; n <= 20; n++)
        {
            Assert.False(GameEngine.IsFinished(g));
            // A always bids and takes everything; B and C bid 1 and take nothing.
            GameEngine.AddRound(g, R((n, n), (1, 0), (1, 0)));
        }
        Assert.True(GameEngine.IsFinished(g));
        Assert.Equal(A, Assert.Single(GameEngine.Winners(g)));
        Assert.Equal(-200, GameEngine.Totals(g)[B.Id]);
        Assert.Equal(0, GameStats.RoundsUntilEnd(g));

        var awards = AwardsByKind(g);
        Assert.Equal((A, "20 of 20 bids exact"), (awards["Sharpshooter"].Player, awards["Sharpshooter"].Detail));
        Assert.Equal((A, "+220 in round 20"), (awards["BigRound"].Player, awards["BigRound"].Detail));
        Assert.False(awards.ContainsKey("Overreacher")); // B and C tie
    }

    [Fact]
    public void InsightsAndChances()
    {
        var g = New();
        GameEngine.AddRound(g, R((1, 1), (0, 0), (1, 0)));
        GameEngine.AddRound(g, R((0, 0), (2, 0), (0, 2)));
        var insights = GameStats.Insights(g, Texts("wizard")).ToList();
        Assert.Contains(insights, i => i.Title == "🎯 Spot on: A");
        Assert.Contains(insights, i => i.Title == "📉 B bid 2 but took 0");
        Assert.Contains(insights, i => i.Title == "⏳ 18 rounds to go");
        var chances = GameStats.WinChances(g);
        Assert.Equal(1, chances.Values.Sum(), 6);
        Assert.True(chances[A.Id] > chances[C.Id]);
    }
}
