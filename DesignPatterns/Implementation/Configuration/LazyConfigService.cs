#nullable enable
using System;
using System.Collections.Generic;

namespace LogHub.Configuration;

/// <summary>
/// Синглтон через Lazy&lt;T&gt;: потокобезопасная ленивая инициализация без ручной блокировки.
/// Глобальная точка доступа осталась, поэтому проблема с тестами та же, что у классического варианта.
/// </summary>
public sealed class LazyConfigService : IConfigService
{
    private static readonly Lazy<LazyConfigService> Holder =
        new Lazy<LazyConfigService>(() => new LazyConfigService());

    private readonly Dictionary<string, string> _values = new Dictionary<string, string>();

    private LazyConfigService()
    {
    }

    public static LazyConfigService Instance => Holder.Value;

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