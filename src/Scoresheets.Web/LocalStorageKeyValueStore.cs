using Scoresheets.UI.Services;
using Microsoft.JSInterop;

namespace Scoresheets.Web;

/// <summary>Browser localStorage: data stays on this device/browser, no server or account needed.</summary>
public sealed class LocalStorageKeyValueStore(IJSRuntime js) : IKeyValueStore
{
    private const string Ns = "scoresheets:";

    public async Task<string?> GetAsync(string key) =>
        await js.InvokeAsync<string?>("localStorage.getItem", Ns + key);

    public async Task SetAsync(string key, string value) =>
        await js.InvokeVoidAsync("localStorage.setItem", Ns + key, value);

    public async Task<IReadOnlyList<string>> KeysAsync(string prefix) =>
        (await js.InvokeAsync<string[]>("scoresheetsKeys", Ns + prefix)).Select(k => k[Ns.Length..]).ToList();
}
