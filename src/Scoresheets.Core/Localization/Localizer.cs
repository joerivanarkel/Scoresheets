using System.Globalization;

namespace Scoresheets.Core.Localization;

/// <summary>
/// Looks up UI strings for the current language. Switching language raises <see cref="Changed"/>
/// so the UI re-renders immediately; no restart or reload needed.
/// </summary>
public sealed class Localizer
{
    private static readonly CultureInfo NlCulture = CultureInfo.GetCultureInfo("nl-NL");
    private static readonly CultureInfo EnCulture = CultureInfo.GetCultureInfo("en-GB");

    public Language Language { get; private set; } = Language.En;
    public CultureInfo Culture => Language == Language.Nl ? NlCulture : EnCulture;
    public event Action? Changed;

    /// <summary>Plain text. A missing key shows the key itself, so gaps are visible rather than blank.</summary>
    public string this[string key] =>
        Texts.For(Language).TryGetValue(key, out var text) ? text
        : Texts.En.TryGetValue(key, out var fallback) ? fallback
        : key;

    /// <summary>True when the key exists in the current language or in English.</summary>
    public bool Has(string key) => Texts.For(Language).ContainsKey(key) || Texts.En.ContainsKey(key);

    /// <summary>Texts for one game: game-specific keys ("take5.Unit") win over the shared ones ("Unit").</summary>
    public GameTexts For(string gameId) => new(this, gameId);

    /// <summary>Formatted text, e.g. L["Round.Title", 6] → "Ronde 6".</summary>
    public string this[string key, params object[] args] => string.Format(Culture, this[key], args);

    /// <summary>Plural form: Plural("Wins", 2) → "2 overwinningen".</summary>
    public string Plural(string key, int count) => this[$"{key}.{(count == 1 ? "One" : "Other")}", count];

    public string Date(DateTime utc) => utc.ToLocalTime().ToString("ddd d MMM", Culture);

    public void Set(Language language)
    {
        if (language == Language) return;
        Language = language;
        Changed?.Invoke();
    }

    /// <summary>Dutch for a Dutch device or browser, English otherwise.</summary>
    public static Language Detect(CultureInfo culture) =>
        culture.TwoLetterISOLanguageName == "nl" ? Language.Nl : Language.En;
}
