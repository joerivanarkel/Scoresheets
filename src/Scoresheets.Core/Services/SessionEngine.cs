using Scoresheets.Core.Games;
using Scoresheets.Core.Models;

namespace Scoresheets.Core.Services;

/// <summary>Rules for a session (games night): starting games and counting wins.</summary>
public static class SessionEngine
{
    public static Session NewSession(GameDefinition def, IEnumerable<Player> players, GameSettings? settings = null)
    {
        var session = new Session { GameId = def.Id, Players = players.ToList(), Settings = settings ?? def.DefaultSettings() };
        StartNextGame(session);
        return session;
    }

    /// <summary>
    /// Changes the limit and house rules for the rest of the session. The current game takes them too while it
    /// hasn't started (no rounds, no bids entered); a started game keeps its own settings, so its result never changes.
    /// Returns true when the current game changed as well.
    /// </summary>
    public static bool ChangeSettings(Session session, GameSettings settings)
    {
        var def = GameCatalog.Get(session.GameId);
        if (!def.IsValidTarget(settings.TargetScore))
            throw new ArgumentException($"{settings.TargetScore} is not a valid limit for {def.Name}.");
        session.Settings = settings;
        if (session.CurrentGame is { } g && NotStarted(g))
        {
            g.Settings = settings;
            return true;
        }
        return false;
    }

    /// <summary>True for a game without rounds or pending bids: its settings can still change.</summary>
    public static bool NotStarted(Game g) => g.Rounds.Count == 0 && g.Pending is null;

    /// <summary>The number of the first game that new settings apply to.</summary>
    public static int SettingsApplyFrom(Session session) =>
        session.CurrentGame is { } g && NotStarted(g) ? g.Number : session.Games.Count + 1;

    /// <summary>Returns the game in progress, or starts a new one with the session's players.</summary>
    public static Game StartNextGame(Session session)
    {
        if (session.CurrentGame is { } current && !GameEngine.IsFinished(current)) return current;
        var game = GameEngine.NewGame(GameCatalog.Get(session.GameId), session.Players, session.Settings, session.Games.Count + 1);
        session.Games.Add(game);
        return game;
    }

    /// <summary>Games won per player (a shared win counts for each winner).</summary>
    public static IReadOnlyDictionary<Guid, int> Wins(Session session)
    {
        var wins = session.Players.ToDictionary(p => p.Id, _ => 0);
        foreach (var game in session.Games)
            foreach (var w in GameEngine.Winners(game))
                wins[w.Id] = wins.GetValueOrDefault(w.Id) + 1;
        return wins;
    }

    public static IReadOnlyList<(Player Player, int Wins)> WinRanking(Session session)
    {
        var wins = Wins(session);
        return session.Players.Select(p => (p, wins[p.Id])).OrderByDescending(x => x.Item2).ToList();
    }

    public static int FinishedGames(Session session) => session.Games.Count(GameEngine.IsFinished);

    public static void End(Session session)
    {
        // An unfinished game with no rounds is just noise.
        if (session.CurrentGame is { Rounds.Count: 0 } empty) session.Games.Remove(empty);
        session.EndedAt ??= DateTime.UtcNow;
    }
}
