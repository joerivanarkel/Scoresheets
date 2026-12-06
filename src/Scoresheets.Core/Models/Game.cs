namespace Scoresheets.Core.Models;

public sealed class Game
{
    public Guid Id { get; init; } = Guid.NewGuid();
    /// <summary>Which game this is (a <c>GameDefinition.Id</c>, e.g. "take5").</summary>
    public string GameId { get; set; } = "";
    /// <summary>1-based number of this game within its session.</summary>
    public int Number { get; set; } = 1;
    public DateTime StartedAt { get; init; } = DateTime.UtcNow;
    public DateTime? FinishedAt { get; set; }
    public GameSettings Settings { get; set; } = new();
    public List<Player> Players { get; set; } = [];
    public List<Round> Rounds { get; set; } = [];
    /// <summary>
    /// Inputs entered before the round is played, for games with two-step entry (Wizard bids).
    /// Saved with the game, so closing the app mid-round keeps them. Null when no round is pending.
    /// </summary>
    public Dictionary<Guid, int>? Pending { get; set; }
}
