using Scoresheets.Core.Models;

namespace Scoresheets.Core.Services;

/// <summary>Per player over a session. <see cref="Rate"/> is the game's own rate (bust %, clean %, exact bids %), or null.</summary>
public sealed record SessionPlayerStats(Player Player, int Wins, int Games, double AveragePlace, int Points, int LongestStreak, double? Rate);

/// <summary>Analysis of a whole session (games night). Only finished games count.</summary>
public static class SessionStats
{
    /// <summary>Per player: wins, average finishing place (ties share a place), points, longest win streak and the game's rate. Most wins first.</summary>
    public static IReadOnlyList<SessionPlayerStats> ForPlayers(Session s)
    {
        var games = s.Games.Where(GameEngine.IsFinished).ToList();
        var def = Games.GameCatalog.Get(s.GameId);
        return s.Players.Select(p =>
        {
            int wins = 0, streak = 0, longest = 0, points = 0, hits = 0, of = 0, played = 0;
            double places = 0;
            foreach (var g in games)
            {
                if (g.Players.All(x => x.Id != p.Id)) { streak = 0; continue; }
                played++;
                var totals = GameEngine.Totals(g);
                var mine = totals[p.Id];
                places += 1 + totals.Values.Count(t => def.Better(t, mine));
                points += mine;
                if (def.SessionRate is { } rate) { var (h, o) = rate.Count(g, p.Id); hits += h; of += o; }
                if (GameEngine.Winners(g).Any(w => w.Id == p.Id)) { wins++; longest = Math.Max(longest, ++streak); }
                else streak = 0;
            }
            return new SessionPlayerStats(p, wins, played, played == 0 ? 0 : places / played, points, longest,
                def.SessionRate is null ? null : of == 0 ? 0 : hits / (double)of);
        })
        .OrderByDescending(x => x.Wins).ThenBy(x => x.AveragePlace).ToList();
    }

    /// <summary>Running win count per player: index 0 = 0, index n = after the n-th finished game.</summary>
    public static IReadOnlyDictionary<Guid, int[]> WinsOverTime(Session s)
    {
        var games = s.Games.Where(GameEngine.IsFinished).ToList();
        var result = s.Players.ToDictionary(p => p.Id, _ => new int[games.Count + 1]);
        for (var i = 0; i < games.Count; i++)
        {
            var winners = GameEngine.Winners(games[i]);
            foreach (var (id, series) in result)
                series[i + 1] = series[i] + (winners.Any(w => w.Id == id) ? 1 : 0);
        }
        return result;
    }
}
