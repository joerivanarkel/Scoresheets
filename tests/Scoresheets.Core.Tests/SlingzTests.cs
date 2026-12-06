using Scoresheets.Core.Games.Slingz;
using Scoresheets.Core.Models;
using Scoresheets.Core.Services;
using static Scoresheets.Core.Tests.TestHelpers;

namespace Scoresheets.Core.Tests;

public class SlingzTests
{
    private static readonly SlingzGame Def = new();
    private static readonly Player A = new() { Name = "A" }, B = new() { Name = "B" }, C = new() { Name = "C" };

    [Fact]
    public void EndsAt40AndFewestBoltsWins()
    {
        Assert.Equal(40, Def.DefaultSettings().TargetScore);
        var g = Play(Def, [A, B, C], [0, 8, 12], [5, 0, 14], [3, 9, 0]);
        Assert.False(GameEngine.IsFinished(g)); // 8, 17, 26
        GameEngine.AddRound(g, S((A, 0), (B, 6), (C, 15))); // C 41
        Assert.Equal(A, Assert.Single(GameEngine.Winners(g)));
    }

    [Fact]
    public void UsesItsOwnWords()
    {
        var g = Play(Def, [A, B, C], [0, 8, 12], [0, 5, 0]);
        var t = Texts("slingz");
        Assert.Equal("out", t["Round.Quick"]);
        Assert.Equal("bolts", t["Unit"]);
        var insights = GameStats.Insights(g, t).Select(i => i.Title).ToList();
        Assert.Contains("🎯 Slung all cards: A, C", insights);
        Assert.Contains("🎯 A: out first 2 rounds in a row", insights);
    }

    [Fact]
    public void RejectsImpossibleScores()
    {
        var g = GameEngine.NewGame(Def, [A, B]);
        Assert.ThrowsAny<ArgumentException>(() => GameEngine.AddRound(g, S((A, 51), (B, 0))));
    }
}
