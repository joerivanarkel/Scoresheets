using Scoresheets.Core.Localization;
using Scoresheets.Core.Models;
using Scoresheets.Core.Services;

namespace Scoresheets.Core.Games;

/// <summary>
/// Shared rules for "collect as few penalty points as possible" games (Take 5, Slingz):
/// one number per player per round, 0 is a clean round, the game ends after a round in which someone
/// reaches the limit, and the lowest total wins (ties share the win).
/// </summary>
public abstract class PenaltyGame : GameDefinition
{
    public override ScoreDirection Direction => ScoreDirection.LowerWins;
    public override TieRule Tie => TieRule.SharedWin;

    /// <summary>On a roll: at most this many points over the last 3 rounds.</summary>
    public abstract int RollMax { get; }
    /// <summary>Cold streak: at least this many points over the last 3 rounds.</summary>
    public abstract int ColdMin { get; }
    public const int MinCleanStreak = 2, MinCleanSheet = 2;

    public override IReadOnlyList<StatColumn> StatColumns =>
    [
        new("Stats.Worst", (g, id, _) => GameStats.Scores(g, id).DefaultIfEmpty(0).Max().ToString()),
        new("Stats.Clean", (g, id, _) => GameStats.Scores(g, id).Count(v => v == 0).ToString()),
    ];

    public override (string HeaderKey, Func<Game, Guid, (int Hits, int Of)> Count)? SessionRate =>
        ("Stats.Rate", (g, id) => (GameStats.Scores(g, id).Count(v => v == 0), g.Rounds.Count));

    public override IEnumerable<Insight> Insights(Game g, GameTexts t)
    {
        var n = g.Rounds.Count;
        if (GameStats.HighestOfRound(g, n) is { } worst)
            yield return new(t["Insight.WorstRound", t.Names(worst.Players.Select(p => p.Name)), worst.Score]);

        if (GameStats.ZeroInRound(g, n) is { Count: > 0 } clean)
            yield return new(t["Insight.Clean", string.Join(", ", clean.Select(p => p.Name))]);

        if (GameStats.ChanceInsight(g, t) is { } chance)
        {
            yield return chance;
            if (GameStats.RoundsUntilEnd(g) is { } rounds and > 0)
                yield return new(t.Plural("Insight.EndsIn", rounds), Away(g, t));
        }

        var recent = GameStats.Recent(g);
        if (GameStats.Clear(recent, x => x.Points, highest: false) is { } roll && roll.Points <= RollMax)
            yield return new(t["Insight.Roll", roll.Player.Name, roll.Points]);
        if (GameStats.Clear(recent, x => x.Points, highest: true) is { } cold && cold.Points >= ColdMin)
            yield return new(t["Insight.Cold", cold.Player.Name, cold.Points]);

        foreach (var p in g.Players)
            if (GameStats.TrailingStreak(g, p.Id, v => v == 0) is var streak and >= MinCleanStreak)
                yield return new(t["Insight.CleanStreak", p.Name, streak]);
    }

    /// <summary>"Ben is 9 away from 66": the player closest to the limit.</summary>
    public static string? Away(Game g, GameTexts t) => GameStats.ClosestToTarget(g) is { } c
        ? t["Standings.Away", c.Player.Name, c.Left, g.Settings.TargetScore]
        : null;

    public override IEnumerable<Award> Awards(Game g, GameTexts t)
    {
        // Magnet: most points in one round, by one player only.
        var hits = g.Rounds.SelectMany(r => g.Players.Select(p => (p, r.Number, Score: GameEngine.RoundScore(r, p.Id))))
            .OrderByDescending(x => x.Score).ThenBy(x => x.Number).ToList();
        var big = hits[0];
        if (big.Score > 0 && hits.Where(x => x.Score == big.Score).Select(x => x.p.Id).Distinct().Count() == 1)
            yield return new("Magnet", t["Award.Magnet"], big.p, t["Award.Magnet.Detail", big.Score, big.Number]);

        // Clean sheet: most clean rounds (a clear maximum, at least MinCleanSheet).
        var clean = GameStats.Clear(g.Players.Select(p => (Player: p, Count: GameStats.Scores(g, p.Id).Count(v => v == 0))), x => x.Count, highest: true);
        if (clean is { } c && c.Count >= MinCleanSheet)
            yield return new("CleanSheet", t["Award.CleanSheet"], c.Player, t["Award.CleanSheet.Detail", c.Count]);
    }
}
