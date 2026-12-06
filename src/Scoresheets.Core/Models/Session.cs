using System.Text.Json.Serialization;

namespace Scoresheets.Core.Models;

/// <summary>A games night: the same players playing several games of one kind in a row.</summary>
public sealed class Session
{
    public Guid Id { get; init; } = Guid.NewGuid();
    /// <summary>Which game is played (a <c>GameDefinition.Id</c>).</summary>
    public string GameId { get; set; } = "";
    public DateTime StartedAt { get; init; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }
    public List<Player> Players { get; set; } = [];
    public GameSettings Settings { get; set; } = new();
    public List<Game> Games { get; set; } = [];

    [JsonIgnore] public bool IsActive => EndedAt is null;
    [JsonIgnore] public Game? CurrentGame => Games.LastOrDefault();
}
