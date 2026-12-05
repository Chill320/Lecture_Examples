using System.Collections.Concurrent;

namespace LogHub;

public sealed class ConfigService : IConfigService
{
    private readonly ConcurrentDictionary<string, string> _values;

    public ConfigService() : this([]) { }

    internal ConfigService(IEnumerable<KeyValuePair<string, string>> values) =>
        _values = new(values, StringComparer.Ordinal);

    public string GetValue(string key) => _values[key];
    public void SetValue(string key, string value) => _values[key] = value;
}
