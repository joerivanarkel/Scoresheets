using Microsoft.JSInterop;
using System.Text.Json;
using Scoresheets.Core.Models;

namespace Scoresheets.UI.Services;

/// <summary>
/// Minimal key/value storage, implemented per host:
/// files in the Android app, localStorage on the website.
/// </summary>
public interface IKeyValueStore
{
    Task<string?> GetAsync(string key);
    Task SetAsync(string key, string value);
    Task<IReadOnlyList<string>> KeysAsync(string prefix);
}

/// <summary>Sessions as JSON on top of any <see cref="IKeyValueStore"/>.</summary>
public sealed class SessionStore(IKeyValueStore kv)
{
    private const string Prefix = "session:";

    public Task SaveAsync(Session session) =>
        kv.SetAsync(Prefix + session.Id, JsonSerializer.Serialize(session, ScoresheetsJsonContext.Default.Session));

    public async Task<Session?> GetAsync(Guid id) => Parse(await kv.GetAsync(Prefix + id));

    /// <summary>All sessions, newest first. Unreadable entries are skipped instead of crashing.</summary>
    public async Task<IReadOnlyList<Session>> GetAllAsync()
    {
        var list = new List<Session>();
        foreach (var key in await kv.KeysAsync(Prefix))
            if (Parse(await kv.GetAsync(key)) is { } s) list.Add(s);
        return list.OrderByDescending(s => s.StartedAt).ToList();
    }

    private static Session? Parse(string? json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try { return JsonSerializer.Deserialize(json, ScoresheetsJsonContext.Default.Session); }
        catch (JsonException) { return null; }
    }
}

/// <summary>Remembers the chosen language.</summary>
public sealed class LanguageSettings(IKeyValueStore kv, Scoresheets.Core.Localization.Localizer localizer)
{
    private const string Key = "setting:language";

    public async Task LoadAsync()
    {
        var saved = await kv.GetAsync(Key);
        localizer.Set(Enum.TryParse<Scoresheets.Core.Localization.Language>(saved, out var lang)
            ? lang
            : Scoresheets.Core.Localization.Localizer.Detect(System.Globalization.CultureInfo.CurrentUICulture));
    }

    public async Task SetAsync(Scoresheets.Core.Localization.Language language)
    {
        localizer.Set(language);
        await kv.SetAsync(Key, language.ToString());
    }
}

public enum ThemeMode { Auto, Light, Dark }

/// <summary>Light, dark or following the device; remembered, and applied to the page through <c>scoresheetsMode</c> in index.html.</summary>
public sealed class ThemeSettings(IKeyValueStore kv, Microsoft.JSInterop.IJSRuntime js)
{
    private const string Key = "setting:theme";

    public ThemeMode Mode { get; private set; } = ThemeMode.Auto;
    public event Action? Changed;

    public async Task LoadAsync()
    {
        Mode = Enum.TryParse<ThemeMode>(await kv.GetAsync(Key), out var mode) ? mode : ThemeMode.Auto;
        await ApplyAsync();
    }

    public async Task SetAsync(ThemeMode mode)
    {
        Mode = mode;
        await kv.SetAsync(Key, mode.ToString());
        await ApplyAsync();
        Changed?.Invoke();
    }

    private async Task ApplyAsync()
    {
        try { await js.InvokeVoidAsync("scoresheetsMode", Mode.ToString().ToLowerInvariant()); }
        catch (Microsoft.JSInterop.JSException) { }
        catch (InvalidOperationException) { }
    }
}
