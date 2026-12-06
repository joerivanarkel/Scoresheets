using System.Globalization;

namespace Scoresheets.Core.Localization;

/// <summary>
/// Texts for one game. A key is looked up as "{gameId}.{key}" first, then as the shared key,
/// so a game can rename shared things ("Unit": "points" vs "bull's heads").
/// </summary>
public sealed class GameTexts(Localizer localizer, string gameId)
{
    public Localizer Localizer => localizer;
    public string GameId => gameId;
    public CultureInfo Culture => localizer.Culture;

    public string this[string key] => localizer.Has($"{gameId}.{key}") ? localizer[$"{gameId}.{key}"] : localizer[key];

    public string this[string key, params object[] args] => string.Format(Culture, this[key], args);

    /// <summary>Plural form: "{key}.One" or "{key}.Other".</summary>
    public string Plural(string key, int count) => this[$"{key}.{(count == 1 ? "One" : "Other")}", count];

    /// <summary>"Anna & Ben" for a list of names.</summary>
    public string Names(IEnumerable<string> names) => string.Join(this["Common.And"], names);
}
