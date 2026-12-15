using System.Collections.Concurrent;

namespace Microsoft.Maui.Storage;

public static class FileSystem
{
    public static string AppDataDirectory => Path.GetTempPath();
}

public sealed class Preferences
{
    private static readonly ConcurrentDictionary<string, object> Values = new();

    public static Preferences Default { get; } = new();

    public T Get<T>(string key, T defaultValue) => Values.TryGetValue(key, out var value) ? (T)value : defaultValue;

    public void Set<T>(string key, T value) => Values[key] = value!;

    public void Remove(string key) => Values.TryRemove(key, out _);
}
