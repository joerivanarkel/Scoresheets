using Scoresheets.Core.Games.Flip7;
using Scoresheets.Core.Games.Take5;
using Scoresheets.Core.Models;
using Scoresheets.Core.Services;

namespace Scoresheets.Core.Tests;

public class SessionTests
{
    private static readonly Player A = new() { Name = "A" }, B = new() { Name = "B" }, C = new() { Name = "C" };

    [Fact]
    public void CountsWinsAcrossGames()
    {
        var s = SessionEngine.NewSession(new Take5Game(), [A, B, C]);
        Assert.Equal("take5", s.GameId);
        var g1 = s.CurrentGame!;
        Assert.Equal("take5", g1.GameId);
        GameEngine.AddRound(g1, new Dictionary<Guid, int> { [A.Id] = 70, [B.Id] = 0, [C.Id] = 5 });

        var g2 = SessionEngine.StartNextGame(s);
        Assert.NotSame(g1, g2);
        Assert.Equal(2, g2.Number);
        Assert.Same(g2, SessionEngine.StartNextGame(s));
        GameEngine.AddRound(g2, new Dictionary<Guid, int> { [A.Id] = 0, [B.Id] = 40, [C.Id] = 30 });
        GameEngine.AddRound(g2, new Dictionary<Guid, int> { [A.Id] = 0, [B.Id] = 0, [C.Id] = 36 });

        var wins = SessionEngine.Wins(s);
        Assert.Equal((1, 1, 0), (wins[A.Id], wins[B.Id], wins[C.Id]));
        Assert.Equal(2, SessionEngine.FinishedGames(s));
    }

    [Fact]
    public void EndingRemovesEmptyGame()
    {
        var s = SessionEngine.NewSession(new Take5Game(), [A, B]);
        SessionEngine.End(s);
        Assert.Empty(s.Games);
        Assert.False(s.IsActive);
    }

    [Fact]
    public void Take5SessionStats()
    {
        var s = SessionEngine.NewSession(new Take5Game(), [A, B], new GameSettings { TargetScore = 50 });
        void Game(int sa, int sb)
        {
            var g = SessionEngine.StartNextGame(s);
            GameEngine.AddRound(g, new Dictionary<Guid, int> { [A.Id] = 0, [B.Id] = 0 });
            GameEngine.AddRound(g, new Dictionary<Guid, int> { [A.Id] = sa, [B.Id] = sb });
        }
        Game(10, 50); Game(5, 60); Game(55, 20);
        SessionEngine.StartNextGame(s);

        var stats = SessionStats.ForPlayers(s);
        Assert.Equal("A", stats[0].Player.Name);
        Assert.Equal((2, 3, 2), (stats[0].Wins, stats[0].Games, stats[0].LongestStreak));
        Assert.Equal(4 / 3.0, stats[0].AveragePlace, 3);
        Assert.Equal(70, stats[0].Points);
        Assert.Equal(0.5, stats[0].Rate);
        Assert.Equal([0, 1, 2, 2], SessionStats.WinsOverTime(s)[A.Id]);
    }

    [Fact]
    public void Flip7SessionStats()
    {
        var s = SessionEngine.NewSession(new Flip7Game(), [A, B, C], new GameSettings { TargetScore = 150 });
        void Game(int sa, int sb)
        {
            var g = SessionEngine.StartNextGame(s);
            GameEngine.AddRound(g, new Dictionary<Guid, int> { [A.Id] = 0, [B.Id] = 0, [C.Id] = 0 });
            GameEngine.AddRound(g, new Dictionary<Guid, int> { [A.Id] = sa, [B.Id] = sb, [C.Id] = 0 });
        }
        Game(171, 100); Game(171, 160); Game(100, 171);
        var a = SessionStats.ForPlayers(s)[0];
        Assert.Equal("A", a.Player.Name);
        Assert.Equal((2, 3, 2, 442), (a.Wins, a.Games, a.LongestStreak, a.Points));
        Assert.Equal(4 / 3.0, a.AveragePlace, 3);
        Assert.Equal(0.5, a.Rate);
    }
}
