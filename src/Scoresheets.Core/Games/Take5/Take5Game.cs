using Scoresheets.Core.Models;

namespace Scoresheets.Core.Games.Take5;

/// <summary>
/// Take 5 / 6 nimmt!: bull's heads are penalty points. 2–10 players; the game ends after the round in which
/// someone reaches 66 (or an agreed 50/100); the lowest total wins. See docs/games/take5.md.
/// </summary>
public sealed class Take5Game : PenaltyGame
{
    public const string GameId = "take5";
    public override string Id => GameId;
    public override string Name => "Take 5";
    public override string Accent => "#F2B33D";
    public override GamePalette Palette { get; } = new("#0E3B2E", "#FFF8EC", "#F1E5CF", "#E8DCC6", "#13201B", "#22352D", "#2C4238");
    public override int MinPlayers => 2;
    public override int MaxPlayers => 10;
    public override EndCondition End { get; } = new TargetReached([50, 66, 100], 66, 10, 500);
    public override IReadOnlyList<InputField> Fields { get; } = [Score(Deck.TotalBullHeads, new QuickValue(0, "Round.Quick"))];
    public override int RollMax => 3;
    public override int ColdMin => 30;
    public override int ComebackThreshold => 15;

    /// <summary>The whole deck has 171 bull's heads, so a round can't add up to more.</summary>
    public override RoundError? Validate(Game game, int roundNumber, IReadOnlyDictionary<Guid, int[]> inputs)
    {
        var total = game.Players.Sum(p => inputs[p.Id][0]);
        return total > Deck.TotalBullHeads ? new RoundError("Round.TooMany", total, Deck.TotalBullHeads) : null;
    }

    public override bool IsPlausibleRound(int[] scores) => scores.Sum() <= Deck.TotalBullHeads;
}
