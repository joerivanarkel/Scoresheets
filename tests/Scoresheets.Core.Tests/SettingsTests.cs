using Scoresheets.Core.Games;
using Scoresheets.Core.Games.Flip7;
using Scoresheets.Core.Games.Slingz;
using Scoresheets.Core.Games.Take5;
using Scoresheets.Core.Games.Wizard;
using Scoresheets.Core.Models;
using Scoresheets.Core.Services;

namespace Scoresheets.Core.Tests;

public class SettingsTests
{
    private static readonly Player A = new() { Name = "A" }, B = new() { Name = "B" }, C = new() { Name = "C" };
    private static Dictionary<Guid, int> S(int a, int b) => new() { [A.Id] = a, [B.Id] = b };

    [Theory]
    [InlineData(typeof(Flip7Game), 49, 1001)]
    [InlineData(typeof(Take5Game), 9, 501)]
    [InlineData(typeof(SlingzGame), 9, 201)]
    public void OwnLimitMustBeInRange(Type game, int tooLow, int tooHigh)
    {
        var def = (GameDefinition)Activator.CreateInstance(game)!;
        var players = new[] { A, B, C };
        Assert.ThrowsAny<ArgumentException>(() => GameEngine.NewGame(def, players, new GameSettings { TargetScore = tooLow }));
        Assert.ThrowsAny<ArgumentException>(() => GameEngine.NewGame(def, players, new GameSettings { TargetScore = tooHigh }));
        GameEngine.NewGame(def, players, new GameSettings { TargetScore = tooLow + 1 });
        GameEngine.NewGame(def, players, new GameSettings { TargetScore = tooHigh - 1 });
    }

    [Fact]
    public void FixedRoundGamesIgnoreTheLimit() => Assert.True(new WizardGame().IsValidTarget(0));

    [Fact]
    public void Take5EndsAtAnOwnLimit()
    {
        var s = SessionEngine.NewSession(new Take5Game(), [A, B], new GameSettings { TargetScore = 30 });
        var g = s.CurrentGame!;
        GameEngine.AddRound(g, S(29, 0));
        Assert.False(GameEngine.IsFinished(g));
        GameEngine.AddRound(g, S(1, 5));
        Assert.True(GameEngine.IsFinished(g));
    }

    [Fact]
    public void NewSettingsApplyToTheNextGameAndKeepStartedGames()
    {
        var s = SessionEngine.NewSession(new Take5Game(), [A, B], new GameSettings { TargetScore = 30 });
        var g1 = s.CurrentGame!;
        GameEngine.AddRound(g1, S(10, 0));
        Assert.Equal(2, SessionEngine.SettingsApplyFrom(s));

        Assert.False(SessionEngine.ChangeSettings(s, new GameSettings { TargetScore = 50 })); // game 1 has started
        Assert.Equal(30, g1.Settings.TargetScore);
        GameEngine.AddRound(g1, S(25, 0));                                                   // A 35 ≥ 30
        Assert.True(GameEngine.IsFinished(g1));
        Assert.Equal(B, Assert.Single(GameEngine.Winners(g1)));

        var g2 = SessionEngine.StartNextGame(s);
        Assert.Equal(50, g2.Settings.TargetScore);
        Assert.Equal(2, SessionEngine.SettingsApplyFrom(s));                                 // game 2 hasn't started
        Assert.True(SessionEngine.ChangeSettings(s, new GameSettings { TargetScore = 100 }));
        Assert.Equal(100, g2.Settings.TargetScore);
        Assert.Equal(30, g1.Settings.TargetScore);                                           // finished game unchanged
        Assert.True(GameEngine.IsFinished(g1));
    }

    [Fact]
    public void HouseRuleCanBeSwitchedForTheNextGame()
    {
        var s = SessionEngine.NewSession(new WizardGame(), [A, B, C]);
        var g1 = s.CurrentGame!;
        g1.Pending = new() { [A.Id] = 1, [B.Id] = 0, [C.Id] = 0 };                          // bids entered: started
        Assert.False(SessionEngine.ChangeSettings(s, new GameSettings { Options = [WizardGame.NoEvenBids] }));
        Assert.False(g1.Settings.Has(WizardGame.NoEvenBids));
        Assert.True(s.Settings.Has(WizardGame.NoEvenBids));
    }

    [Fact]
    public void ChangingToAnInvalidLimitIsRefused()
    {
        var s = SessionEngine.NewSession(new SlingzGame(), [A, B]);
        Assert.Throws<ArgumentException>(() => SessionEngine.ChangeSettings(s, new GameSettings { TargetScore = 5 }));
        Assert.Equal(40, s.Settings.TargetScore);
    }
}
