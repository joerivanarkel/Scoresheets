using Scoresheets.Core.Games;
using Scoresheets.Core.Localization;
using Scoresheets.Core.Models;
using Scoresheets.Core.Services;

namespace Scoresheets.Core.Tests;

internal static class TestHelpers
{
    public static GameTexts Texts(string gameId) => new Localizer().For(gameId);

    /// <summary>A game of the given kind; each row is one round, one score per player in seating order.</summary>
    public static Game Play(GameDefinition def, Player[] players, params int[][] rounds) =>
        Play(def, players, null, rounds);

    public static Game Play(GameDefinition def, Player[] players, GameSettings? settings, params int[][] rounds)
    {
        var g = GameEngine.NewGame(def, players, settings);
        foreach (var r in rounds)
            GameEngine.AddRound(g, players.Select((p, i) => (p.Id, r[i])).ToDictionary(x => x.Id, x => x.Item2));
        return g;
    }

    public static Dictionary<Guid, int> S(params (Player P, int Score)[] scores) => scores.ToDictionary(x => x.P.Id, x => x.Score);

    public static Dictionary<string, Award> AwardsByKind(Game g) => GameStats.Awards(g, Texts(g.GameId)).ToDictionary(a => a.Kind);
}
