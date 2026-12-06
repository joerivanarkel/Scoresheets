namespace Scoresheets.Core.Models;

public sealed class Player
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Name { get; set; }
    public string ColorHex { get; set; } = "#FF5A4E";
}
