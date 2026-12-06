using Scoresheets.Core.Games;
using Scoresheets.Core.Localization;
using Scoresheets.Core.Models;

namespace Scoresheets.Core.Services;

public sealed record PlayerStats(Player Player, int Rounds, double Average, int Max, int Min, double Spread);

/// <summary>
/// Analysis of one game that works for every game: it only looks at round scores and the game's direction
/// (higher or lower wins) and end condition. Games add their own insights and awards on top.
/// </summary>
public static class GameStats
{
    public const int StreakRounds = 3, MinSteadyRounds = 3;

    public static int[] Scores(Game g, Guid id) => g.Rounds.Select(r => GameEngine.RoundScore(r, id)).ToArray();

    private static GameDefinition Def(Game g) => GameEngine.Definition(g);

    /// <summary>Average, highest and lowest round, and spread (standard deviation) per player, in ranking order.</summary>
    public static IReadOnlyList<PlayerStats> ForPlayers(Game g) =>
        GameEngine.Ranking(g).Select(x =>
        {
            var s = Scores(g, x.Player.Id);
            var n = s.Length;
            var avg = n == 0 ? 0 : s.Average();
            var spread = n == 0 ? 0 : Math.Sqrt(s.Sum(v => (v - avg) * (v - avg)) / n);
            return new PlayerStats(x.Player, n, avg, n == 0 ? 0 : s.Max(), n == 0 ? 0 : s.Min(), spread);
        }).ToList();

    /// <summary>Highest score of the given round (1-based) and who scored it; null when nobody scored above 0.</summary>
    public static (IReadOnlyList<Player> Players, int Score)? HighestOfRound(Game g, int roundNumber)
    {
        if (roundNumber < 1 || roundNumber > g.Rounds.Count) return null;
        var round = g.Rounds[roundNumber - 1];
        var max = g.Players.Max(p => GameEngine.RoundScore(round, p.Id));
        if (max <= 0) return null;
        return (g.Players.Where(p => GameEngine.RoundScore(round, p.Id) == max).ToList(), max);
    }

    /// <summary>Players who scored exactly 0 in the given round (1-based).</summary>
    public static IReadOnlyList<Player> ZeroInRound(Game g, int roundNumber)
    {
        if (roundNumber < 1 || roundNumber > g.Rounds.Count) return [];
        var round = g.Rounds[roundNumber - 1];
        return g.Players.Where(p => GameEngine.RoundScore(round, p.Id) == 0).ToList();
    }

    /// <summary>Rounds in a row, counted back from the last round, whose score matches <paramref name="match"/>.</summary>
    public static int TrailingStreak(Game g, Guid playerId, Func<int, bool> match) =>
        Scores(g, playerId).Reverse().TakeWhile(match).Count();

    /// <summary>Each player's total over the last <see cref="StreakRounds"/> rounds; empty before that many rounds.</summary>
    public static List<(Player Player, int Points)> Recent(Game g) =>
        g.Rounds.Count < StreakRounds ? [] : g.Players.Select(p => (p, Scores(g, p.Id).TakeLast(StreakRounds).Sum())).ToList();

    /// <summary>The single item with the highest (or lowest) key, or default when the top is shared.</summary>
    public static T? Clear<T>(IEnumerable<T> items, Func<T, double> key, bool highest) where T : struct
    {
        var list = (highest ? items.OrderByDescending(key) : items.OrderBy(key)).ToList();
        if (list.Count == 0) return null;
        if (list.Count > 1 && key(list[1]) == key(list[0])) return null;
        return list[0];
    }

    /// <summary>The sole leader (best total) after each round (index 0 = after round 1); null where the lead is shared.</summary>
    public static IReadOnlyList<Guid?> Leaders(Game g)
    {
        var def = Def(g);
        var series = GameEngine.CumulativeSeries(g);
        var result = new List<Guid?>();
        for (var r = 1; r <= g.Rounds.Count; r++)
        {
            var best = def.Best(series.Values.Select(v => v[r]));
            var top = series.Where(kv => kv.Value[r] == best).Select(kv => kv.Key).ToList();
            // With higher-wins, nobody leads while everyone is still at 0 or below.
            var meaningful = def.Direction == ScoreDirection.LowerWins || best > 0;
            result.Add(meaningful && top.Count == 1 ? top[0] : null);
        }
        return result;
    }

    /// <summary>How often the sole lead passed from one player to another, and whether that happened in the last round.</summary>
    public static (int Count, bool InLastRound) LeadChanges(Game g)
    {
        Guid? last = null;
        int count = 0, lastChange = -1;
        var leaders = Leaders(g);
        for (var i = 0; i < leaders.Count; i++)
        {
            if (leaders[i] is not { } id) continue;
            if (last is { } prev && prev != id) { count++; lastChange = i; }
            last = id;
        }
        return (count, lastChange >= 0 && lastChange == leaders.Count - 1);
    }

    /// <summary>Rounds a player needs to reach the target at their average pace: 0 when reached, null without points yet.</summary>
    public static int? RoundsToTarget(Game g, Guid playerId)
    {
        if (Def(g).Target(g) is not { } target) return null;
        var s = Scores(g, playerId);
        var left = target - s.Sum();
        if (left <= 0) return 0;
        if (s.Length == 0 || s.Sum() <= 0) return null;
        return (int)Math.Ceiling(left / s.Average());
    }

    /// <summary>Rounds until someone reaches the target if everyone keeps their own average: 0 when over, null while nobody scored.</summary>
    public static int? RoundsUntilEnd(Game g)
    {
        if (g.Rounds.Count == 0) return null;
        if (GameEngine.IsFinished(g)) return 0;
        if (Def(g).TotalRounds(g) is { } total) return Math.Max(0, total - g.Rounds.Count);
        int? best = null;
        foreach (var p in g.Players)
            if (RoundsToTarget(g, p.Id) is { } r && (best is null || r < best)) best = r;
        return best;
    }

    /// <summary>The player closest to the target (highest total, first in seating order on a tie) and how far they are from it.</summary>
    public static (Player Player, int Left)? ClosestToTarget(Game g)
    {
        if (g.Players.Count == 0 || Def(g).Target(g) is not { } target) return null;
        var totals = GameEngine.Totals(g);
        var top = g.Players.OrderByDescending(p => totals[p.Id]).First();
        return (top, Math.Max(0, target - totals[top.Id]));
    }

    /// <summary>
    /// Chance to win per player (0..1), by simulating the rest of the game many times. Each simulated round score is drawn
    /// from the player's own scores so far, mixed with everyone's so two lucky or unlucky rounds don't decide it.
    /// Follows the game's direction, end condition and tie rule. Deterministic for the same game state.
    /// </summary>
    public static IReadOnlyDictionary<Guid, double> WinChances(Game g, int simulations = 2000)
    {
        var def = Def(g);
        var players = g.Players;
        var chances = players.ToDictionary(p => p.Id, _ => 0.0);
        if (players.Count == 0) return chances;
        if (GameEngine.IsFinished(g))
        {
            var winners = GameEngine.Winners(g);
            foreach (var w in winners) chances[w.Id] = 1.0 / winners.Count;
            return chances;
        }
        if (g.Rounds.Count == 0)
        {
            foreach (var p in players) chances[p.Id] = 1.0 / players.Count;
            return chances;
        }

        var own = players.Select(p => Scores(g, p.Id)).ToArray();
        var pool = own.SelectMany(s => s).ToArray();
        var totalsNow = GameEngine.Totals(g);
        var start = players.Select(p => totalsNow[p.Id]).ToArray();
        var ownWeight = g.Rounds.Count / (g.Rounds.Count + 4.0);
        var seed = g.Id.GetHashCode() ^ (g.Rounds.Count * 7919) ^ pool.Sum() * 31;
        var rng = new Random(seed);
        var wins = new double[players.Count];
        var totals = new int[players.Count];
        var round = new int[players.Count];
        var target = def.Target(g);
        var roundsLeft = def.TotalRounds(g) is { } total ? total - g.Rounds.Count : (int?)null;

        for (var sim = 0; sim < simulations; sim++)
        {
            Array.Copy(start, totals, totals.Length);
            for (var r = 0; r < 200; r++)
            {
                if (roundsLeft is { } left && r >= left) { Score(); break; }
                // Draw a round; redraw a few times if the game says it's impossible.
                for (var attempt = 0; attempt < 5; attempt++)
                {
                    for (var i = 0; i < round.Length; i++)
                    {
                        var from = rng.NextDouble() < ownWeight ? own[i] : pool;
                        round[i] = from[rng.Next(from.Length)];
                    }
                    if (def.IsPlausibleRound(round)) break;
                }
                for (var i = 0; i < totals.Length; i++) totals[i] += round[i];
                if (target is { } t && totals.Max() >= t)
                {
                    var best = def.Best(totals);
                    if (def.Tie == TieRule.PlayAnotherRound && totals.Count(x => x == best) > 1) continue;
                    Score();
                    break;
                }
            }
        }
        var sum = wins.Sum();
        for (var i = 0; i < players.Count; i++) chances[players[i].Id] = sum == 0 ? 1.0 / players.Count : wins[i] / sum;
        return chances;

        void Score()
        {
            var best = def.Best(totals);
            var top = Enumerable.Range(0, totals.Length).Where(i => totals[i] == best).ToList();
            foreach (var i in top) wins[i] += 1.0 / top.Count;
        }
    }

    /// <summary>Points between the winner and the best other player; null unless there is one winner.</summary>
    public static int? Margin(Game g)
    {
        if (GameEngine.Winners(g) is not [var winner]) return null;
        var totals = GameEngine.Totals(g);
        var others = totals.Where(kv => kv.Key != winner.Id).Select(kv => kv.Value).ToList();
        return others.Count == 0 ? null : Math.Abs(totals[winner.Id] - Def(g).Best(others));
    }

    /// <summary>The round from which the winner led alone until the end; null unless there is one winner.</summary>
    public static int? DecidingRound(Game g)
    {
        if (GameEngine.Winners(g) is not [var winner]) return null;
        var leaders = Leaders(g);
        var r = leaders.Count;
        while (r > 0 && leaders[r - 1] == winner.Id) r--;
        return r < leaders.Count ? r + 1 : null;
    }

    // ---------------------------------------------------------------- insights and awards for every game

    /// <summary>All insights for the standings: new leader, then the game's own, then lead changes.</summary>
    public static IReadOnlyList<Insight> Insights(Game g, GameTexts t)
    {
        var list = new List<Insight>();
        if (g.Rounds.Count == 0) return list;
        string Name(Guid id) => g.Players.First(p => p.Id == id).Name;

        var (changes, newLeader) = LeadChanges(g);
        if (newLeader && Leaders(g)[^1] is { } leader)
            list.Add(new(t["Insight.NewLeader", Name(leader)], changes > 1 ? t.Plural("Insight.LeadChanges", changes) : null));

        list.AddRange(Def(g).Insights(g, t));

        if (!newLeader && changes > 0)
            list.Add(new(t.Plural("Insight.LeadChanges", changes)));
        return list;
    }

    /// <summary>"🎯 Chance to win: Anna 56% · Ben 30% …" while the game is open and has at least two rounds.</summary>
    public static Insight? ChanceInsight(Game g, GameTexts t)
    {
        if (GameEngine.IsFinished(g) || g.Rounds.Count < 2) return null;
        var chances = WinChances(g);
        return new(t["Insight.Chance"], string.Join(" · ", g.Players
            .OrderByDescending(p => chances[p.Id])
            .Select(p => $"{p.Name} {Percent(chances[p.Id])}")));
    }

    public static string Percent(double chance) => chance switch
    {
        0 => "0%",
        < 0.005 => "<1%",
        > 0.995 and < 1 => ">99%",
        _ => $"{Math.Round(chance * 100):0}%"
    };

    /// <summary>All awards for a finished game: the game's own, then Steady, Comeback and Slow starter.</summary>
    public static IReadOnlyList<Award> Awards(Game g, GameTexts t)
    {
        var awards = new List<Award>();
        if (g.Rounds.Count == 0 || !GameEngine.IsFinished(g)) return awards;
        var def = Def(g);
        awards.AddRange(def.Awards(g, t));
        var series = GameEngine.CumulativeSeries(g);
        var higher = def.Direction == ScoreDirection.HigherWins;

        // Steady: smallest spread, after enough rounds to mean something, at least 1 apart from the next.
        if (g.Rounds.Count >= MinSteadyRounds)
        {
            var steady = ForPlayers(g).OrderBy(s => s.Spread).ToList();
            if (steady.Count == 1 || steady[1].Spread - steady[0].Spread >= 1)
                awards.Add(new("Steady", t["Award.Steady"], steady[0].Player, t["Award.Steady.Detail", Math.Round(steady[0].Spread)]));
        }

        // Comeback: the winner was far behind the leader at some point.
        if (GameEngine.Winners(g) is [var winner])
        {
            var deficit = Enumerable.Range(1, g.Rounds.Count).Max(r =>
            {
                var best = def.Best(series.Values.Select(v => v[r]));
                return higher ? best - series[winner.Id][r] : series[winner.Id][r] - best;
            });
            if (deficit >= def.ComebackThreshold)
                awards.Add(new("Comeback", t["Award.Comeback"], winner, t["Award.Comeback.Detail", deficit]));
        }

        // Slow starter: alone in last place after round 3, but finished in the top two.
        if (g.Rounds.Count >= 4 && g.Players.Count >= 3)
        {
            var after3 = g.Players.Select(p => (p, series[p.Id][3])).ToList();
            var worstFirst = (higher ? after3.OrderBy(x => x.Item2) : after3.OrderByDescending(x => x.Item2)).ToList();
            if (worstFirst[1].Item2 != worstFirst[0].Item2)
            {
                var mine = series[worstFirst[0].p.Id][^1];
                var finalPos = 1 + GameEngine.Totals(g).Count(kv => def.Better(kv.Value, mine));
                if (finalPos <= 2)
                    awards.Add(new("SlowStarter", t["Award.SlowStarter"], worstFirst[0].p, t["Award.SlowStarter.Detail", finalPos]));
            }
        }
        return awards;
    }
}
