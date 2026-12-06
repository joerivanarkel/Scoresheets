using Scoresheets.Core.Localization;
using Scoresheets.Core.Models;

namespace Scoresheets.Core.Games;

public enum ScoreDirection { HigherWins, LowerWins }

public enum TieRule
{
    /// <summary>Everyone with the best total wins.</summary>
    SharedWin,
    /// <summary>If the best total is shared once the game would end, keep playing rounds.</summary>
    PlayAnotherRound
}

/// <summary>When a game is over.</summary>
public abstract record EndCondition;

/// <summary>
/// After a round in which someone's total reaches the target: one of <paramref name="Options"/>,
/// or the players' own limit from <paramref name="Min"/> to <paramref name="Max"/>.
/// </summary>
public sealed record TargetReached(int[] Options, int Default, int Min, int Max) : EndCondition;

/// <summary>After a fixed number of rounds, which depends on the number of players.</summary>
public sealed record FixedRounds(Func<int, int> RoundsFor) : EndCondition;

/// <summary>A one-tap button next to an input field that fills in a value (e.g. "Bust" = 0).</summary>
public sealed record QuickValue(int Value, string LabelKey);

/// <summary>
/// One number typed per player per round. <paramref name="Max"/> is the upper bound;
/// a game can lower it per round with <see cref="GameDefinition.FieldMax"/>.
/// </summary>
public sealed record InputField(string Key, int Min, int Max, QuickValue? Quick = null);

/// <summary>Why a round can't be saved: a text key and its arguments.</summary>
public sealed record RoundError(string Key, params object[] Args);

/// <summary>A short observation for the standings: a title and an optional detail line.</summary>
public sealed record Insight(string Title, string? Detail = null);

/// <summary>An award on the result screen: already-translated title and detail.</summary>
public sealed record Award(string Kind, string Title, Player Player, string Detail);

/// <summary>An extra column in the "stats per player" table.</summary>
public sealed record StatColumn(string HeaderKey, Func<Game, Guid, GameTexts, string> Value);

/// <summary>
/// A game's colours: <paramref name="Deep"/> for the frame and the result banner, <paramref name="Paper"/> for the page,
/// <paramref name="Sand"/> for chips and secondary buttons, <paramref name="Line"/> for borders; the Dark* colours
/// replace Paper, Sand and Line in dark mode (tinted with the game's hue).
/// </summary>
public sealed record GamePalette(string Deep, string Paper, string Sand, string Line, string DarkPaper, string DarkSand, string DarkLine)
{
    /// <summary>The app's own colours, used on the home screen.</summary>
    public static readonly GamePalette Neutral = new("#1D2433", "#FAF7F2", "#ECE6DC", "#E2DBCF", "#171B26", "#2A3040", "#333A4C");
}

/// <summary>A house rule that can be switched on in setup.</summary>
public sealed record HouseRule(string Key);

/// <summary>
/// Everything the framework needs to know about one game. Add a game by subclassing this,
/// adding its texts and registering it in <see cref="GameCatalog"/>.
/// </summary>
public abstract class GameDefinition
{
    /// <summary>Stable id used in saved data, routes and text keys (e.g. "take5").</summary>
    public abstract string Id { get; }
    /// <summary>The game's name. Game names aren't translated.</summary>
    public abstract string Name { get; }
    /// <summary>Accent colour for this game's screens.</summary>
    public abstract string Accent { get; }
    /// <summary>Text colour on top of <see cref="Accent"/>.</summary>
    public virtual string OnAccent => "#1D2433";
    /// <summary>Page, frame and border colours for this game's screens.</summary>
    public virtual GamePalette Palette => GamePalette.Neutral;

    public abstract int MinPlayers { get; }
    public abstract int MaxPlayers { get; }
    public abstract ScoreDirection Direction { get; }
    public virtual TieRule Tie => TieRule.SharedWin;
    public abstract EndCondition End { get; }
    public virtual IReadOnlyList<HouseRule> HouseRules => [];

    /// <summary>The numbers typed per player per round. Most games have one.</summary>
    public abstract IReadOnlyList<InputField> Fields { get; }

    /// <summary>
    /// True when the first field is entered before the round is played and the rest after it
    /// (Wizard: bids, then tricks).
    /// </summary>
    public virtual bool TwoStepEntry => false;

    /// <summary>The highest value allowed for a field in the given round (1-based).</summary>
    public virtual int FieldMax(InputField field, Game game, int roundNumber) => field.Max;

    /// <summary>The round score for one player's inputs.</summary>
    public virtual int Score(int[] inputs, Game game, int roundNumber) => inputs[0];

    /// <summary>Checks across players (e.g. "the round adds up to more than the deck has"). Null when fine.</summary>
    public virtual RoundError? Validate(Game game, int roundNumber, IReadOnlyDictionary<Guid, int[]> inputs) => null;

    /// <summary>Checks on the first step of a two-step round (e.g. Wizard's bid house rule). Null when fine.</summary>
    public virtual RoundError? ValidatePending(Game game, int roundNumber, IReadOnlyDictionary<Guid, int> firstValues) => null;

    /// <summary>A simulated round for the win chance must satisfy this (e.g. Take 5: at most 171 heads).</summary>
    public virtual bool IsPlausibleRound(int[] scores) => true;

    /// <summary>Game-specific observations for the standings, most newsworthy first.</summary>
    public virtual IEnumerable<Insight> Insights(Game game, GameTexts t) => [];

    /// <summary>Game-specific awards for a finished game.</summary>
    public virtual IEnumerable<Award> Awards(Game game, GameTexts t) => [];

    /// <summary>Columns in the per-player stats table after Avg (the spread column always comes last).</summary>
    public abstract IReadOnlyList<StatColumn> StatColumns { get; }

    /// <summary>Header key and value of the game-specific rate in the session stats (e.g. bust %).</summary>
    public virtual (string HeaderKey, Func<Game, Guid, (int Hits, int Of)> Count)? SessionRate => null;

    /// <summary>Winner must be at least this much worse than the leader at some point for the Comeback award.</summary>
    public virtual int ComebackThreshold => 20;

    // Helpers for subclasses.
    protected static InputField Score(int max, QuickValue? quick = null) => new("score", 0, max, quick);

    public int? Target(Game game) => End is TargetReached ? game.Settings.TargetScore : null;

    public int? TotalRounds(Game game) => End is FixedRounds f ? f.RoundsFor(game.Players.Count) : null;

    /// <summary>True when <paramref name="a"/> is a better total than <paramref name="b"/>.</summary>
    public bool Better(int a, int b) => Direction == ScoreDirection.HigherWins ? a > b : a < b;

    /// <summary>The best of the given totals.</summary>
    public int Best(IEnumerable<int> totals) => Direction == ScoreDirection.HigherWins ? totals.Max() : totals.Min();

    /// <summary>True when the limit is allowed for this game (always for games with a fixed number of rounds).</summary>
    public bool IsValidTarget(int target) => End is not TargetReached t || (target >= t.Min && target <= t.Max);

    /// <summary>Default settings for a new session.</summary>
    public GameSettings DefaultSettings() => new() { TargetScore = End is TargetReached t ? t.Default : 0 };
}
