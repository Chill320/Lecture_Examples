using System.Collections.Concurrent;

namespace LogHub;

public sealed class ClassicConfigService : IConfigService
{
    private static readonly object SyncRoot = new();
    private static ClassicConfigService? _instance;
    private readonly ConcurrentDictionary<string, string> _values = new(StringComparer.Ordinal);

    private ClassicConfigService() { }

    public static ClassicConfigService Instance()
    {
        lock (SyncRoot)
        {
            return _instance ??= new ClassicConfigService();
        }
    }

    public string GetValue(string key) => _values[key];
    public void SetValue(string key, string value) => _values[key] = value;
}
