using Scoresheets.Core.Localization;
using Scoresheets.Core.Models;
using Scoresheets.Core.Services;

namespace Scoresheets.Core.Games.Flip7;

/// <summary>
/// Flip 7: push your luck. A round scores 0–171 (0 = bust). The game ends after a round in which someone has 200
/// (or an agreed 150/250); the highest total wins, and a tie at the top plays another round. See docs/games/flip7.md.
/// </summary>
public sealed class Flip7Game : GameDefinition
{
    public const string GameId = "flip7";
    /// <summary>Highest possible round: (6..12) × 2 + 30 in modifiers + 15 bonus.</summary>
    public const int MaxRoundScore = 171;
    public const int HotThreshold = 90, MinBustStreak = 2, MinGamblerBusts = 2;

    public override string Id => GameId;
    public override string Name => "Flip 7";
    public override string Accent => "#FF5A4E";
    public override GamePalette Palette { get; } = new("#0F1B2D", "#FFF4F1", "#FBE1DA", "#F2D3CB", "#1F1618", "#3A2629", "#46303A");
    public override string OnAccent => "#FFFFFF";
    public override int MinPlayers => 3;
    public override int MaxPlayers => 18;
    public override ScoreDirection Direction => ScoreDirection.HigherWins;
    public override TieRule Tie => TieRule.PlayAnotherRound;
    public override EndCondition End { get; } = new TargetReached([150, 200, 250], 200, 50, 1000);
    public override IReadOnlyList<InputField> Fields { get; } = [Score(MaxRoundScore, new QuickValue(0, "Round.Quick"))];

    public override IReadOnlyList<StatColumn> StatColumns =>
    [
        new("Stats.Best", (g, id, _) => GameStats.Scores(g, id).DefaultIfEmpty(0).Max().ToString()),
        new("Stats.Busts", (g, id, _) => GameStats.Scores(g, id).Count(v => v == 0).ToString()),
    ];

    public override (string HeaderKey, Func<Game, Guid, (int Hits, int Of)> Count)? SessionRate =>
        ("Stats.Rate", (g, id) => (GameStats.Scores(g, id).Count(v => v == 0), g.Rounds.Count));

    public override IEnumerable<Insight> Insights(Game g, GameTexts t)
    {
        var n = g.Rounds.Count;
        if (GameStats.HighestOfRound(g, n) is { } best)
            yield return new(t["Insight.BestRound", t.Names(best.Players.Select(p => p.Name)), best.Score]);

        if (GameStats.ChanceInsight(g, t) is { } chance)
        {
            yield return chance;
            yield return new(t["Insight.Pace", g.Settings.TargetScore], string.Join(" · ", g.Players
                .Select(p => (p.Name, Rounds: GameStats.RoundsToTarget(g, p.Id)))
                .OrderBy(x => x.Rounds ?? int.MaxValue)
                .Select(x => x.Rounds switch { 0 => $"{x.Name} {t["Insight.Reached"]}", null => $"{x.Name} –", var r => $"{x.Name} ~{r}" })));
        }

        if (GameStats.Clear(GameStats.Recent(g), x => x.Points, highest: true) is { } hot && hot.Points >= HotThreshold)
            yield return new(t["Insight.Hot", hot.Player.Name, hot.Points]);

        foreach (var p in g.Players)
            if (GameStats.TrailingStreak(g, p.Id, v => v == 0) is var streak and >= MinBustStreak)
                yield return new(t["Insight.BustStreak", p.Name, streak]);
    }

    public override IEnumerable<Award> Awards(Game g, GameTexts t)
    {
        // Big hit: highest single round (earliest on a tie).
        var big = g.Rounds.SelectMany(r => g.Players.Select(p => (p, r.Number, Score: GameEngine.RoundScore(r, p.Id))))
            .OrderByDescending(x => x.Score).ThenBy(x => x.Number).First();
        if (big.Score > 0) yield return new("BigHit", t["Award.BigHit"], big.p, t["Award.BigHit.Detail", big.Score, big.Number]);

        // Gambler: most busts (a clear maximum).
        var busts = GameStats.Clear(g.Players.Select(p => (Player: p, Count: GameStats.Scores(g, p.Id).Count(v => v == 0))), x => x.Count, highest: true);
        if (busts is { } b && b.Count >= MinGamblerBusts)
            yield return new("Gambler", t["Award.Gambler"], b.Player, t["Award.Gambler.Detail", b.Count]);
    }
}
