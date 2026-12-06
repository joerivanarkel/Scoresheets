using Scoresheets.Core.Localization;
using Scoresheets.Core.Models;
using Scoresheets.Core.Services;

namespace Scoresheets.Core.Games.Wizard;

/// <summary>
/// Wizard: a trick-taking game played over 60 / players rounds; round n deals n cards. Before a round every player
/// bids how many tricks they'll take. Exactly right: 20 + 10 per trick. Wrong: −10 per trick off.
/// The highest total after the last round wins. See docs/games/wizard.md.
/// </summary>
public sealed class WizardGame : GameDefinition
{
    public const string GameId = "wizard";
    public const int Bid = 0, Tricks = 1;
    /// <summary>House rule: the bids of a round may not add up to the number of tricks, so someone must miss.</summary>
    public const string NoEvenBids = "noEvenBids";
    public const int MinExactStreak = 3, MinOverbids = 2;

    public override string Id => GameId;
    public override string Name => "Wizard";
    public override string Accent => "#2F7DE1";
    public override GamePalette Palette { get; } = new("#10203F", "#F2F6FD", "#DDE8F8", "#D0DCEF", "#121A2B", "#22304A", "#2C3B58");
    public override string OnAccent => "#FFFFFF";
    public override int MinPlayers => 3;
    public override int MaxPlayers => 6;
    public override ScoreDirection Direction => ScoreDirection.HigherWins;
    public override EndCondition End { get; } = new FixedRounds(players => 60 / players);
    public override IReadOnlyList<HouseRule> HouseRules { get; } = [new(NoEvenBids)];
    public override IReadOnlyList<InputField> Fields { get; } = [new("bid", 0, 20), new("tricks", 0, 20)];
    public override bool TwoStepEntry => true;
    public override int ComebackThreshold => 60;

    /// <summary>Round n deals n cards, so bids and tricks are 0..n.</summary>
    public override int FieldMax(InputField field, Game game, int roundNumber) => roundNumber;

    public static int ScoreFor(int bid, int tricks) => bid == tricks ? 20 + 10 * tricks : -10 * Math.Abs(bid - tricks);

    public override int Score(int[] inputs, Game game, int roundNumber) => ScoreFor(inputs[Bid], inputs[Tricks]);

    public override RoundError? Validate(Game game, int roundNumber, IReadOnlyDictionary<Guid, int[]> inputs)
    {
        var tricks = game.Players.Sum(p => inputs[p.Id][Tricks]);
        if (tricks != roundNumber) return new RoundError("Round.TricksTotal", tricks, roundNumber);
        return ValidatePending(game, roundNumber, game.Players.ToDictionary(p => p.Id, p => inputs[p.Id][Bid]));
    }

    public override RoundError? ValidatePending(Game game, int roundNumber, IReadOnlyDictionary<Guid, int> bids) =>
        game.Settings.Has(NoEvenBids) && game.Players.Sum(p => bids[p.Id]) == roundNumber
            ? new RoundError("Round.BidsEven", roundNumber)
            : null;

    private static (int Bid, int Tricks) Of(Round r, Guid id) =>
        r.Inputs.TryGetValue(id, out var v) && v.Length == 2 ? (v[Bid], v[Tricks]) : (-1, -1);

    public static int ExactBids(Game g, Guid id) => g.Rounds.Count(r => Of(r, id) is var x && x.Bid == x.Tricks);
    public static int Overbids(Game g, Guid id) => g.Rounds.Count(r => Of(r, id) is var x && x.Bid > x.Tricks);

    public override IReadOnlyList<StatColumn> StatColumns =>
    [
        new("Stats.Best", (g, id, _) => GameStats.Scores(g, id).DefaultIfEmpty(0).Max().ToString()),
        new("Stats.Exact", (g, id, _) => $"{ExactBids(g, id)}/{g.Rounds.Count}"),
    ];

    public override (string HeaderKey, Func<Game, Guid, (int Hits, int Of)> Count)? SessionRate =>
        ("Stats.Rate", (g, id) => (ExactBids(g, id), g.Rounds.Count));

    public override IEnumerable<Insight> Insights(Game g, GameTexts t)
    {
        var n = g.Rounds.Count;
        var last = g.Rounds[^1];
        var exact = g.Players.Where(p => Of(last, p.Id) is var x && x.Bid == x.Tricks).ToList();
        if (exact.Count > 0) yield return new(t["Insight.Exact", string.Join(", ", exact.Select(p => p.Name))]);

        // The biggest miss of the round, if it was off by 2 or more.
        var miss = g.Players.Select(p => (p, x: Of(last, p.Id))).OrderByDescending(m => Math.Abs(m.x.Bid - m.x.Tricks)).First();
        if (Math.Abs(miss.x.Bid - miss.x.Tricks) >= 2)
            yield return new(t["Insight.Missed", miss.p.Name, miss.x.Bid, miss.x.Tricks]);

        if (GameStats.ChanceInsight(g, t) is { } chance)
        {
            yield return chance;
            var left = (TotalRounds(g) ?? n) - n;
            if (left > 0) yield return new(t.Plural("Insight.RoundsLeft", left), t["Insight.NextRound", n + 1]);
        }

        foreach (var p in g.Players)
        {
            var streak = 0;
            for (var i = n - 1; i >= 0 && Of(g.Rounds[i], p.Id) is var x && x.Bid == x.Tricks; i--) streak++;
            if (streak >= MinExactStreak) yield return new(t["Insight.ExactStreak", p.Name, streak]);
        }
    }

    public override IEnumerable<Award> Awards(Game g, GameTexts t)
    {
        var sharp = GameStats.Clear(g.Players.Select(p => (Player: p, Count: ExactBids(g, p.Id))), x => x.Count, highest: true);
        if (sharp is { } s && s.Count > 0)
            yield return new("Sharpshooter", t["Award.Sharpshooter"], s.Player, t["Award.Sharpshooter.Detail", s.Count, g.Rounds.Count]);

        var over = GameStats.Clear(g.Players.Select(p => (Player: p, Count: Overbids(g, p.Id))), x => x.Count, highest: true);
        if (over is { } o && o.Count >= MinOverbids)
            yield return new("Overreacher", t["Award.Overreacher"], o.Player, t["Award.Overreacher.Detail", o.Count]);

        var big = GameStats.Clear(g.Rounds.SelectMany(r => g.Players.Select(p => (Player: p, r.Number, Score: GameEngine.RoundScore(r, p.Id)))),
            x => x.Score, highest: true);
        if (big is { } b && b.Score > 0)
            yield return new("BigRound", t["Award.BigRound"], b.Player, t["Award.BigRound.Detail", b.Score, b.Number]);
    }
}
