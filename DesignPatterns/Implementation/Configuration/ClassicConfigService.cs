#nullable enable

namespace LogHub.Configuration;

/// <summary>
/// Сервис конфигурации времени выполнения: пары «ключ — значение».
/// Три реализации ниже отличаются только способом получения экземпляра,
/// поэтому их удобно сравнивать на тестах.
/// </summary>
public interface IConfigService
{
    /// <summary>Возвращает значение ключа; для неизвестного ключа бросает KeyNotFoundException.</summary>
    string GetValue(string key);

    void SetValue(string key, string value);
}
