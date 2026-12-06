using Scoresheets.Core.Games.Flip7;
using Scoresheets.Core.Models;
using Scoresheets.Core.Services;
using static Scoresheets.Core.Tests.TestHelpers;

namespace Scoresheets.Core.Tests;

/// <summary>Ported from Flip7Scoresheet. Flip 7 needs 3 players, so C scores 0 where the original used two.</summary>
public class Flip7EngineTests
{
    private static readonly Flip7Game Def = new();
    private static readonly Player A = new() { Name = "A" }, B = new() { Name = "B" }, C = new() { Name = "C" };

    private static Game New() => GameEngine.NewGame(Def, [A, B, C]);
    private static Dictionary<Guid, int> S2(int sa, int sb) => S((A, sa), (B, sb), (C, 0));

    [Fact]
    public void CumulativeSeriesStartsAtZero()
    {
        var g = New();
        GameEngine.AddRound(g, S2(20, 0));
        GameEngine.AddRound(g, S2(5, 30));
        Assert.Equal([0, 20, 25], GameEngine.CumulativeSeries(g)[A.Id]);
        Assert.Equal([0, 0, 30], GameEngine.CumulativeSeries(g)[B.Id]);
        Assert.Equal(20, GameEngine.Totals(g, afterRounds: 1)[A.Id]);
    }

    [Fact]
    public void FinishesAtTargetWithHighestWinning()
    {
        var g = New();
        Assert.Equal(200, g.Settings.TargetScore);
        GameEngine.AddRound(g, S2(150, 171));
        GameEngine.AddRound(g, S2(10, 28));
        Assert.False(GameEngine.IsFinished(g)); // 160 vs 199
        GameEngine.AddRound(g, S2(60, 1));
        Assert.True(GameEngine.IsFinished(g));   // 220 vs 200: highest wins, not first past 200
        Assert.Equal(A, Assert.Single(GameEngine.Winners(g)));
        Assert.Equal(A, GameEngine.Ranking(g)[0].Player);
    }

    [Fact]
    public void TieAtTopPlaysAnotherRound()
    {
        var g = New();
        GameEngine.AddRound(g, S2(100, 100));
        GameEngine.AddRound(g, S2(100, 100));
        Assert.False(GameEngine.IsFinished(g));
        Assert.True(GameEngine.IsTieBreak(g));
        GameEngine.AddRound(g, S2(5, 0));
        Assert.Equal(A, Assert.Single(GameEngine.Winners(g)));
    }

    [Fact]
    public void EditingRoundReopensGame()
    {
        var g = New();
        GameEngine.AddRound(g, S2(150, 10));
        GameEngine.AddRound(g, S2(60, 10));
        GameEngine.ReplaceRound(g, 2, S2(6, 10));
        Assert.False(GameEngine.IsFinished(g));
        Assert.Null(g.FinishedAt);
    }

    [Fact]
    public void RejectsMissingOrImpossibleScores()
    {
        var g = New();
        Assert.ThrowsAny<ArgumentException>(() => GameEngine.AddRound(g, S((A, 10))));
        Assert.ThrowsAny<ArgumentException>(() => GameEngine.AddRound(g, S2(172, 0)));
        Assert.ThrowsAny<ArgumentException>(() => GameEngine.AddRound(g, S2(-1, 0)));
        GameEngine.AddRound(g, S2(171, 171)); // no round total limit in Flip 7
    }

    [Fact]
    public void NeedsThreePlayers() => Assert.ThrowsAny<ArgumentException>(() => GameEngine.NewGame(Def, [A, B]));
}

public class Flip7StatsTests
{
    private static readonly Flip7Game Def = new();
    private static readonly Player A = new() { Name = "A" }, B = new() { Name = "B" }, C = new() { Name = "C" };
    private static Game Play(params int[][] rounds) => TestHelpers.Play(Def, [A, B, C], rounds);
    private static List<string> Insights(Game g) => GameStats.Insights(g, Texts("flip7")).Select(i => i.Title).ToList();

    [Fact]
    public void PlayerStatsCountBustsAverageAndSpread()
    {
        var g = Play([10, 0, 20], [30, 0, 20], [20, 60, 20]);
        var stats = GameStats.ForPlayers(g).ToDictionary(s => s.Player.Name);
        Assert.Equal(20, stats["A"].Average);
        Assert.Equal(30, stats["A"].Max);
        Assert.Equal(0, stats["C"].Spread);
        Assert.Equal(["60", "2"], Def.StatColumns.Select(c => c.Value(g, B.Id, Texts("flip7"))));
    }

    [Fact]
    public void BestOfRoundAndPace()
    {
        var g = Play([40, 40, 10], [50, 20, 0]);
        var best = GameStats.HighestOfRound(g, 1)!.Value;
        Assert.Equal(40, best.Score);
        Assert.Equal(2, best.Players.Count);
        Assert.Null(GameStats.HighestOfRound(Play([0, 0, 0]), 1));
        Assert.Equal(3, GameStats.RoundsToTarget(g, A.Id)); // 110 left at 45 a round
        Assert.Null(GameStats.RoundsToTarget(Play([0, 0, 0]), A.Id));
        Assert.Contains("⭐ Best round: A +50", Insights(g));
    }

    [Fact]
    public void LeadChangesAndNewLeader()
    {
        var g = Play([30, 10, 0], [0, 30, 0], [0, 0, 10], [0, 0, 80]); // A, B, B, C
        Assert.Equal((2, true), GameStats.LeadChanges(g));
        Assert.Equal((0, false), GameStats.LeadChanges(Play([30, 10, 0], [10, 10, 10])));
        Assert.Null(GameStats.Leaders(Play([0, 0, 0]))[0]); // nobody leads at 0
    }

    [Fact]
    public void StreaksAndHotHand()
    {
        var insights = Insights(Play([10, 5, 40], [10, 0, 40], [10, 0, 40]));
        Assert.Contains("💥 B: 2 busts in a row", insights);
        Assert.Contains("🔥 C is on fire: +120 in the last 3 rounds", insights);
        Assert.DoesNotContain(Insights(Play([10, 5, 40], [10, 0, 40])), i => i.StartsWith("🔥"));
    }

    [Fact]
    public void WinChancesAddUpAndFavourTheLeader()
    {
        var g = Play([60, 20, 10], [60, 25, 15], [50, 20, 10]);
        var c = GameStats.WinChances(g);
        Assert.Equal(1, c.Values.Sum(), 6);
        Assert.True(c[A.Id] > 0.8);
        Assert.Equal(c, GameStats.WinChances(g));
    }

    [Fact]
    public void FinishedGameHasMarginDecidingRoundAndAwards()
    {
        var g = Play([0, 50, 10], [0, 40, 10], [60, 10, 5], [70, 0, 90], [80, 10, 100]);
        Assert.True(GameEngine.IsFinished(g)); // A 210, B 110, C 215
        Assert.Equal(C, Assert.Single(GameEngine.Winners(g)));
        Assert.Equal(5, GameStats.Margin(g));
        Assert.Equal(5, GameStats.DecidingRound(g));

        var awards = AwardsByKind(g);
        Assert.Equal((C, "100 points in round 5"), (awards["BigHit"].Player, awards["BigHit"].Detail));
        Assert.Equal(A, awards["Gambler"].Player);
        Assert.Equal((C, "was 75 points behind"), (awards["Comeback"].Player, awards["Comeback"].Detail));
        Assert.Equal(C, awards["SlowStarter"].Player);
    }
}
