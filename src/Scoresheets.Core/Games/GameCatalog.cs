using Scoresheets.Core.Games.Flip7;
using Scoresheets.Core.Games.Slingz;
using Scoresheets.Core.Games.Take5;
using Scoresheets.Core.Games.Wizard;

namespace Scoresheets.Core.Games;

/// <summary>All games the app knows, in the order the game picker shows them.</summary>
public static class GameCatalog
{
    public static readonly IReadOnlyList<GameDefinition> All =
        [new Flip7Game(), new Take5Game(), new SlingzGame(), new WizardGame()];

    public static GameDefinition Get(string id) =>
        All.FirstOrDefault(g => g.Id == id) ?? throw new KeyNotFoundException($"Unknown game '{id}'.");

    public static GameDefinition? Find(string? id) => All.FirstOrDefault(g => g.Id == id);
}
