namespace Scoresheets.Core.Models;

public sealed record GameSettings
{
    /// <summary>The score limit for games that end at a target (ignored for fixed-round games).</summary>
    public int TargetScore { get; init; }

    /// <summary>House rules that are switched on (keys from <c>GameDefinition.HouseRules</c>).</summary>
    public List<string> Options { get; init; } = [];

    public bool Has(string option) => Options.Contains(option);
}
