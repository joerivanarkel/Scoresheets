using Microsoft.JSInterop;
using Scoresheets.Core.Games;

namespace Scoresheets.UI.Services;

/// <summary>
/// The colours of a screen as CSS variables. <see cref="Components.Themed"/> sets them on its content and,
/// through <c>scoresheetsTheme</c> in index.html, on the whole page (frame, page background, browser bar).
/// </summary>
public static class Theme
{
    public const string NeutralAccent = "#F2B33D", NeutralOnAccent = "#1D2433";

    public static Dictionary<string, string> Vars(GamePalette p, string accent, string onAccent) => new()
    {
        ["--deep"] = p.Deep,
        ["--l-cream"] = p.Paper, ["--l-sand"] = p.Sand, ["--l-line"] = p.Line,
        ["--d-cream"] = p.DarkPaper, ["--d-sand"] = p.DarkSand, ["--d-line"] = p.DarkLine,
        ["--accent"] = accent, ["--on-accent"] = onAccent
    };

    public static Dictionary<string, string> Vars(GameDefinition game) => Vars(game.Palette, game.Accent, game.OnAccent);

    public static Dictionary<string, string> Neutral => Vars(GamePalette.Neutral, NeutralAccent, NeutralOnAccent);

    public static string Style(Dictionary<string, string> vars) => string.Join(";", vars.Select(kv => $"{kv.Key}:{kv.Value}"));

    /// <summary>Applies the colours to the whole page. Errors are ignored: colours are cosmetic.</summary>
    public static async Task ApplyAsync(IJSRuntime js, Dictionary<string, string> vars)
    {
        try { await js.InvokeVoidAsync("scoresheetsTheme", vars); }
        catch (JSException) { }
        catch (InvalidOperationException) { } // prerendering / no JS yet
    }
}
