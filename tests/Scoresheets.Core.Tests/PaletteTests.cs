using System.Text.RegularExpressions;
using Scoresheets.Core.Games;

namespace Scoresheets.Core.Tests;

public class PaletteTests
{
    private static readonly Regex Hex = new("^#[0-9A-Fa-f]{6}$");

    [Fact]
    public void EveryGameHasItsOwnValidColours()
    {
        foreach (var def in GameCatalog.All)
        {
            var p = def.Palette;
            foreach (var c in new[] { p.Deep, p.Paper, p.Sand, p.Line, p.DarkPaper, p.DarkSand, p.DarkLine, def.Accent, def.OnAccent })
                Assert.Matches(Hex, c);
        }
        var papers = GameCatalog.All.Select(d => d.Palette.Paper.ToUpperInvariant()).ToList();
        Assert.Equal(papers.Count, papers.Distinct().Count());
        Assert.DoesNotContain(GamePalette.Neutral.Paper.ToUpperInvariant(), papers);
        Assert.Equal(GameCatalog.All.Count, GameCatalog.All.Select(d => d.Palette.Deep.ToUpperInvariant()).Distinct().Count());
        var dark = GameCatalog.All.Select(d => d.Palette.DarkPaper.ToUpperInvariant()).Append(GamePalette.Neutral.DarkPaper).ToList();
        Assert.Equal(dark.Count, dark.Distinct().Count());
    }
}
