#nullable enable
using System.Collections.Generic;

namespace LogHub.Configuration;

/// <summary>
/// Обычный класс с публичным конструктором. Сколько экземпляров будет жить
/// (один на приложение, на область или на каждый запрос), решает контейнер
/// через AddSingleton / AddScoped / AddTransient, а не сам класс.
/// </summary>
public sealed class ConfigService : IConfigService
{
    private readonly Dictionary<string, string> _values = new Dictionary<string, string>();

    public string GetValue(string key)
    {
        lock (_values)
        {
            if (_values.TryGetValue(key, out string? value))
            {
                return value;
            }
        }

        throw new KeyNotFoundException($"Ключ '{key}' не найден");
    }

    public void SetValue(string key, string value)
    {
        lock (_values)
        {
            _values[key] = value;
        }
    }
}
