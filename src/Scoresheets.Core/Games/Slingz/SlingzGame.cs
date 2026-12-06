namespace Scoresheets.Core.Games.Slingz;

/// <summary>
/// Slingz (Quickstop): at the end of a round, everyone scores the lightning bolts on the cards left in their hand;
/// the player who got rid of all cards scores 0. The game ends after the round in which someone reaches 40;
/// the lowest total wins. Sources disagree on details: see docs/games/slingz.md.
/// </summary>
public sealed class SlingzGame : PenaltyGame
{
    public const string GameId = "slingz";
    public override string Id => GameId;
    public override string Name => "Slingz";
    public override string Accent => "#7C5CFF";
    public override GamePalette Palette { get; } = new("#1E1838", "#F7F4FF", "#E9E3FB", "#DCD4F3", "#19152A", "#2C2546", "#372F55");
    public override string OnAccent => "#FFFFFF";
    public override int MinPlayers => 2;
    public override int MaxPlayers => 8;
    public override EndCondition End { get; } = new TargetReached([30, 40, 50], 40, 10, 200);
    public override IReadOnlyList<InputField> Fields { get; } = [Score(50, new QuickValue(0, "Round.Quick"))];
    public override int RollMax => 2;
    public override int ColdMin => 18;
    public override int ComebackThreshold => 8;
}
