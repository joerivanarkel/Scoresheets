using System.Globalization;
using System.Text.RegularExpressions;
using Scoresheets.Core.Localization;

namespace Scoresheets.Core.Tests;

public partial class LocalizationTests
{
    [Fact]
    public void BothLanguagesHaveTheSameKeys()
    {
        Assert.Empty(Texts.En.Keys.Except(Texts.Nl.Keys));
        Assert.Empty(Texts.Nl.Keys.Except(Texts.En.Keys));
    }

    [Fact]
    public void PlaceholdersMatchPerKey()
    {
        foreach (var (key, en) in Texts.En)
            Assert.True(Placeholders(en).SetEquals(Placeholders(Texts.Nl[key])), $"Placeholders differ for '{key}'");
    }

    [Fact]
    public void SwitchesLanguageAndNotifies()
    {
        var l = new Localizer();
        var changed = 0;
        l.Changed += () => changed++;
        Assert.Equal("Round 6", l["Round.Title", 6]);
        l.Set(Language.Nl);
        Assert.Equal("Ronde 6", l["Round.Title", 6]);
        Assert.Equal("2 overwinningen", l.Plural("Wins", 2));
        Assert.Equal("1 overwinning", l.Plural("Wins", 1));
        Assert.Equal(1, changed);
    }

    [Fact]
    public void EveryGameHasItsTexts()
    {
        foreach (var def in Scoresheets.Core.Games.GameCatalog.All)
        {
            var t = new Localizer().For(def.Id);
            var keys = new[] { "Game.Tagline", "Unit", "Round.Hint", "Stats.Rate" }
                .Concat(def.StatColumns.Select(c => c.HeaderKey))
                .Concat(def.Fields.Where(f => f.Quick is not null).Select(f => f.Quick!.LabelKey))
                .Concat(def.HouseRules.Select(h => $"HouseRule.{h.Key}"));
            foreach (var key in keys)
                Assert.True(new Localizer().Has($"{def.Id}.{key}") || new Localizer().Has(key), $"{def.Id}: missing '{key}'");
        }
    }

    [Fact]
    public void GameKeysOverrideSharedKeys()
    {
        var l = new Localizer();
        Assert.Equal("points", l.For("flip7")["Unit"]);
        Assert.Equal("bull's heads", l.For("take5")["Unit"]);
        l.Set(Language.Nl);
        Assert.Equal("hoornossen", l.For("take5")["Unit"]);
    }

    [Fact]
    public void UnknownKeyIsShownAsIs() => Assert.Equal("No.Such.Key", new Localizer()["No.Such.Key"]);

    [Theory]
    [InlineData("nl-NL", Language.Nl)]
    [InlineData("nl-BE", Language.Nl)]
    [InlineData("en-US", Language.En)]
    [InlineData("de-DE", Language.En)]
    public void DetectsLanguageFromCulture(string culture, Language expected) =>
        Assert.Equal(expected, Localizer.Detect(CultureInfo.GetCultureInfo(culture)));

    private static HashSet<string> Placeholders(string s) =>
        PlaceholderRegex().Matches(s).Select(m => m.Value).ToHashSet();

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex PlaceholderRegex();
}
