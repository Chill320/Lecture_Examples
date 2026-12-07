using System.Reflection;

namespace LogHub;

public sealed class SinkRegistry(IEnumerable<ILogSinkFactory> factories)
{
    private readonly Dictionary<string, ILogSinkFactory> _factories =
        factories.ToDictionary(factory => factory.Name, StringComparer.Ordinal);

    public ILogSink Open(ProcessingOptions options) =>
        _factories.TryGetValue(options.Sink, out var factory)
            ? factory.Create(options)
            : throw new NotSupportedException($"Приёмник '{options.Sink}' не поддерживается");

    public static SinkRegistry Discover(Assembly assembly)
    {
        var factories = assembly.GetExportedTypes()
            .Where(type => type.IsClass && !type.IsAbstract && typeof(ILogSinkFactory).IsAssignableFrom(type))
            .Select(type => (ILogSinkFactory)Activator.CreateInstance(type)!);
        return new(factories);
    }
}