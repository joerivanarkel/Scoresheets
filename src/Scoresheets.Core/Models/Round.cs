namespace Scoresheets.Core.Models;

public sealed class Round
{
    public int Number { get; set; }
    /// <summary>Round score per player (key = Player.Id), as worked out by the game definition.</summary>
    public Dictionary<Guid, int> Scores { get; set; } = [];
    /// <summary>
    /// What was typed per player, one value per input field (e.g. Wizard: bid, tricks).
    /// For single-score games this is just the score.
    /// </summary>
    public Dictionary<Guid, int[]> Inputs { get; set; } = [];
}
