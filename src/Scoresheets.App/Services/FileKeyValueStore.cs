using Scoresheets.UI.Services;

namespace Scoresheets.App.Services;

/// <summary>One file per key in the app's private data folder. Writes are atomic (temp file + move).</summary>
public sealed class FileKeyValueStore : IKeyValueStore
{
    private readonly string _dir = Path.Combine(FileSystem.AppDataDirectory, "store");
    private readonly SemaphoreSlim _lock = new(1, 1);

    public FileKeyValueStore() => Directory.CreateDirectory(_dir);

    // Keys look like "session:<guid>"; ':' isn't allowed in file names everywhere.
    private string PathFor(string key) => Path.Combine(_dir, key.Replace(':', '~') + ".json");
    private static string KeyFor(string path) => Path.GetFileNameWithoutExtension(path).Replace('~', ':');

    public async Task<string?> GetAsync(string key)
    {
        var path = PathFor(key);
        return File.Exists(path) ? await File.ReadAllTextAsync(path) : null;
    }

    public async Task SetAsync(string key, string value)
    {
        await _lock.WaitAsync();
        try
        {
            var path = PathFor(key);
            await File.WriteAllTextAsync(path + ".tmp", value);
            File.Move(path + ".tmp", path, overwrite: true);
        }
        finally { _lock.Release(); }
    }

    public Task<IReadOnlyList<string>> KeysAsync(string prefix) =>
        Task.FromResult<IReadOnlyList<string>>(Directory.EnumerateFiles(_dir, "*.json")
            .Select(KeyFor).Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList());
}
