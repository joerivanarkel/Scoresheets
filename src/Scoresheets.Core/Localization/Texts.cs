using Scoresheets.Core.Games.Flip7;
using Scoresheets.Core.Games.Slingz;
using Scoresheets.Core.Games.Take5;
using Scoresheets.Core.Games.Wizard;

namespace Scoresheets.Core.Localization;

/// <summary>
/// All UI strings: the shared table plus one table per game, whose keys start with the game id ("take5.Unit").
/// A game key overrides the shared key of the same name (see <see cref="GameTexts"/>).
/// Placeholders use string.Format syntax ({0}, {1}). Keys ending in ".One"/".Other" are plural forms.
/// A unit test checks both languages have the same keys and placeholders.
/// </summary>
public static class Texts
{
    public static readonly IReadOnlyDictionary<string, string> En =
        Merge(CommonTexts.En, Flip7Texts.En, Take5Texts.En, SlingzTexts.En, WizardTexts.En);

    public static readonly IReadOnlyDictionary<string, string> Nl =
        Merge(CommonTexts.Nl, Flip7Texts.Nl, Take5Texts.Nl, SlingzTexts.Nl, WizardTexts.Nl);

    public static IReadOnlyDictionary<string, string> For(Language language) =>
        language == Language.Nl ? Nl : En;

    private static Dictionary<string, string> Merge(params IReadOnlyDictionary<string, string>[] tables)
    {
        var all = new Dictionary<string, string>();
        foreach (var table in tables)
            foreach (var (key, value) in table)
                all.Add(key, value); // throws on a duplicate key, so a typo can't silently override
        return all;
    }
}
