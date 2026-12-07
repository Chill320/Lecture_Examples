using System.Collections.Concurrent;

namespace LogHub;

public sealed class LazyConfigService : IConfigService
{
    private static readonly Lazy<LazyConfigService> Shared = new(() => new LazyConfigService());
    private readonly ConcurrentDictionary<string, string> _values = new(StringComparer.Ordinal);

    private LazyConfigService() { }

    public static LazyConfigService Instance() => Shared.Value;
    public string GetValue(string key) => _values[key];
    public void SetValue(string key, string value) => _values[key] = value;
}
