using Scoresheets.Core.Games;
using Scoresheets.Core.Models;

namespace Scoresheets.Core.Services;

/// <summary>
/// Rules for one game, driven by its <see cref="GameDefinition"/>: totals, standings, validation and when the game ends.
/// </summary>
public static class GameEngine
{
    public static GameDefinition Definition(Game game) => GameCatalog.Get(game.GameId);

    public static Game NewGame(GameDefinition def, IEnumerable<Player> players, GameSettings? settings = null, int number = 1)
    {
        var list = players.ToList();
        if (list.Count < def.MinPlayers || list.Count > def.MaxPlayers)
            throw new ArgumentException($"{def.Name} is played with {def.MinPlayers} to {def.MaxPlayers} players.");
        settings ??= def.DefaultSettings();
        if (!def.IsValidTarget(settings.TargetScore))
            throw new ArgumentException($"{settings.TargetScore} is not a valid limit for {def.Name}.");
        return new Game { GameId = def.Id, Players = list, Settings = settings, Number = number };
    }

    public static int RoundScore(Round round, Guid playerId) => round.Scores.GetValueOrDefault(playerId);

    /// <summary>The first error in these inputs for the given round, or null when the round can be saved.</summary>
    public static RoundError? Check(Game game, int roundNumber, IReadOnlyDictionary<Guid, int[]> inputs)
    {
        var def = Definition(game);
        foreach (var p in game.Players)
        {
            if (!inputs.TryGetValue(p.Id, out var values) || values.Length != def.Fields.Count)
                return new RoundError("Round.Missing", p.Name);
            for (var i = 0; i < def.Fields.Count; i++)
            {
                var f = def.Fields[i];
                var max = def.FieldMax(f, game, roundNumber);
                if (values[i] < f.Min || values[i] > max)
                    return new RoundError("Round.Invalid", p.Name, f.Min, max);
            }
        }
        return def.Validate(game, roundNumber, inputs);
    }

    public static Round AddRound(Game game, IDictionary<Guid, int[]> inputs)
    {
        var number = game.Rounds.Count + 1;
        var round = new Round { Number = number };
        Fill(game, round, inputs);
        game.Rounds.Add(round);
        game.Pending = null;
        UpdateFinished(game);
        return round;
    }

    /// <summary>Shortcut for single-score games: one number per player.</summary>
    public static Round AddRound(Game game, IDictionary<Guid, int> scores) =>
        AddRound(game, scores.ToDictionary(kv => kv.Key, kv => new[] { kv.Value }));

    public static void ReplaceRound(Game game, int roundNumber, IDictionary<Guid, int[]> inputs)
    {
        Fill(game, game.Rounds.Single(r => r.Number == roundNumber), inputs);
        UpdateFinished(game);
    }

    public static void ReplaceRound(Game game, int roundNumber, IDictionary<Guid, int> scores) =>
        ReplaceRound(game, roundNumber, scores.ToDictionary(kv => kv.Key, kv => new[] { kv.Value }));

    public static void RemoveLastRound(Game game)
    {
        if (game.Rounds.Count == 0) return;
        game.Rounds.RemoveAt(game.Rounds.Count - 1);
        UpdateFinished(game);
    }

    private static void Fill(Game game, Round round, IDictionary<Guid, int[]> inputs)
    {
        var dict = new Dictionary<Guid, int[]>(inputs);
        if (Check(game, round.Number, dict) is { } error)
            throw new ArgumentException($"{error.Key}: {string.Join(", ", error.Args)}");
        var def = Definition(game);
        round.Inputs = game.Players.ToDictionary(p => p.Id, p => dict[p.Id].ToArray());
        round.Scores = game.Players.ToDictionary(p => p.Id, p => def.Score(dict[p.Id], game, round.Number));
    }

    /// <summary>Totals after the given number of rounds (default: all rounds).</summary>
    public static IReadOnlyDictionary<Guid, int> Totals(Game game, int? afterRounds = null)
    {
        var rounds = game.Rounds.Take(afterRounds ?? game.Rounds.Count).ToList();
        return game.Players.ToDictionary(p => p.Id, p => rounds.Sum(r => RoundScore(r, p.Id)));
    }

    /// <summary>Running totals per player: index 0 = 0 (before round 1), index n = after round n.</summary>
    public static IReadOnlyDictionary<Guid, int[]> CumulativeSeries(Game game)
    {
        var result = new Dictionary<Guid, int[]>();
        foreach (var p in game.Players)
        {
            var series = new int[game.Rounds.Count + 1];
            for (var i = 0; i < game.Rounds.Count; i++)
                series[i + 1] = series[i] + RoundScore(game.Rounds[i], p.Id);
            result[p.Id] = series;
        }
        return result;
    }

    /// <summary>True when the end condition is met (target reached / all rounds played) and, if ties must be broken, the best total is unique.</summary>
    public static bool IsFinished(Game game)
    {
        if (game.Rounds.Count == 0) return false;
        var def = Definition(game);
        var totals = Totals(game).Values.ToList();
        var ended = def.End switch
        {
            TargetReached => totals.Max() >= game.Settings.TargetScore,
            FixedRounds f => game.Rounds.Count >= f.RoundsFor(game.Players.Count),
            _ => false
        };
        if (!ended) return false;
        if (def.Tie == TieRule.SharedWin || def.End is FixedRounds) return true;
        var best = def.Best(totals);
        return totals.Count(t => t == best) == 1;
    }

    /// <summary>True when the end is reached but the best total is shared and the game continues (Flip 7).</summary>
    public static bool IsTieBreak(Game game)
    {
        if (game.Rounds.Count == 0 || IsFinished(game)) return false;
        var def = Definition(game);
        return def.End is TargetReached && Totals(game).Values.Max() >= game.Settings.TargetScore;
    }

    public static IReadOnlyList<Player> Winners(Game game)
    {
        if (!IsFinished(game)) return [];
        var totals = Totals(game);
        var best = Definition(game).Best(totals.Values);
        return game.Players.Where(p => totals[p.Id] == best).ToList();
    }

    /// <summary>Players by total, best first (ties keep seating order).</summary>
    public static IReadOnlyList<(Player Player, int Total)> Ranking(Game game)
    {
        var totals = Totals(game);
        var list = game.Players.Select(p => (p, totals[p.Id]));
        return (Definition(game).Direction == ScoreDirection.HigherWins
            ? list.OrderByDescending(x => x.Item2)
            : list.OrderBy(x => x.Item2)).ToList();
    }

    /// <summary>Ranking with shared positions for equal totals (1, 2, 2, 4).</summary>
    public static IEnumerable<(int Pos, Player Player, int Total)> Positions(Game game)
    {
        var ranking = Ranking(game);
        int pos = 0, prev = int.MinValue;
        for (var i = 0; i < ranking.Count; i++)
        {
            if (i == 0 || ranking[i].Total != prev) pos = i + 1;
            prev = ranking[i].Total;
            yield return (pos, ranking[i].Player, ranking[i].Total);
        }
    }

    private static void UpdateFinished(Game game) =>
        game.FinishedAt = IsFinished(game) ? game.FinishedAt ?? DateTime.UtcNow : null;
}
