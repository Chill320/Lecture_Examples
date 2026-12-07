using System.Globalization;

namespace LogHub;

public interface ILogFilter
{
    bool Allows(LogEntry entry);
}

public sealed class FilterChain
{
    private sealed record Link(ILogFilter Filter, Link? Next)
    {
        public bool Allows(LogEntry entry) => Filter.Allows(entry) && (Next?.Allows(entry) ?? true);
    }

    private readonly Link? _first;

    public FilterChain(IEnumerable<ILogFilter> filters)
    {
        foreach (var filter in filters.Reverse())
        {
            _first = new Link(filter, _first);
        }
    }

    public bool Allows(LogEntry entry) => _first?.Allows(entry) ?? true;

    public static FilterChain FromConfiguration(
        ProcessingOptions options, IReadOnlyDictionary<string, Func<ILogFilter>> factories)
    {
        var names = options.Get("filters", "severity")
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return new FilterChain(names.Select(name => factories.TryGetValue(name, out var factory)
            ? factory()
            : throw new NotSupportedException($"Неизвестный фильтр '{name}'.")));
    }
}

public sealed class AgeFilter(DateTimeOffset reference, TimeSpan maximumAge) : ILogFilter
{
    public bool Allows(LogEntry entry) => reference - new DateTimeOffset(entry.Timestamp) <= maximumAge;

    internal static AgeFilter FromConfiguration(ProcessingOptions options, TimeProvider clock)
    {
        var minutes = uint.Parse(options.Get("maxAgeMinutes", "1440"), CultureInfo.InvariantCulture);
        var configuredDate = options.Get("asOf", "");
        var reference = configuredDate.Length == 0 ? clock.GetUtcNow() :
            DateTimeOffset.Parse(configuredDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
        return new AgeFilter(reference, TimeSpan.FromMinutes(minutes));
    }
}

public sealed class DuplicateFilter : ILogFilter
{
    private static readonly HashSet<string> OccurrenceFields = new(StringComparer.OrdinalIgnoreCase)
        { "date", "time", "log-level" };
    private readonly HashSet<(LogEntry Entry, string Fields)> _seen = [];

    public bool Allows(LogEntry entry)
    {
        var details = entry.Fields is null ? "" : System.Text.Json.JsonSerializer.Serialize(
            entry.Fields
                .Where(field => !OccurrenceFields.Contains(field.Key))
                .OrderBy(field => field.Key, StringComparer.OrdinalIgnoreCase));
        return _seen.Add((entry with { Timestamp = default, Severity = "", Fields = null }, details));
    }
}
