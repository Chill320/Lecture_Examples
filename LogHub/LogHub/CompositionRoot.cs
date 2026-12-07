using System.Globalization;
using Microsoft.Extensions.DependencyInjection;

namespace LogHub;

internal static class CompositionRoot
{
    private static readonly IReadOnlyDictionary<string, Func<string, ILogImporter>> Importers =
        new Dictionary<string, Func<string, ILogImporter>>(StringComparer.Ordinal)
        {
            ["w3c"] = path => new W3cLogImporter(path),
            ["pipe"] = path => new PipeLogImporter(path),
            ["memory"] = text => new InMemoryLogImporter(text),
        };

    public static ILogImporter CreateImporter(string source, string input) =>
        Importers.TryGetValue(source, out var factory)
            ? factory(input)
            : throw new NotSupportedException($"Формат источника '{source}' не поддерживается");

    public static ServiceProvider Build(ProcessingOptions options)
    {
        var registry = SinkRegistry.Discover(typeof(CompositionRoot).Assembly);
        var services = new ServiceCollection();
        services.AddSingleton<IConfigService>(_ => new ConfigService(options.Values));
        services.AddSingleton<ILogSink>(_ => registry.Open(options));
        services.AddSingleton<SeverityFilter>();
        services.AddSingleton<LogFormatter>();
        services.AddSingleton(provider =>
        {
            var severity = provider.GetRequiredService<SeverityFilter>();
            var filterFactories = new Dictionary<string, Func<ILogFilter>>(StringComparer.Ordinal)
            {
                ["severity"] = () => severity,
                ["age"] = () => AgeFilter.FromConfiguration(options, TimeProvider.System),
                ["duplicate"] = () => new DuplicateFilter(),
            };
            var model = options.Get("notifications", "push") switch
            {
                "push" => NotificationModel.Push,
                "pull" => NotificationModel.Pull,
                var name => throw new NotSupportedException($"Неизвестная модель уведомлений '{name}'."),
            };
            var notifications = options.Get("pipelineDetails", "false") == "true" ? Console.Error : TextWriter.Null;
            return new LogProcessor(() => FilterChain.FromConfiguration(options, filterFactories),
                provider.GetRequiredService<LogFormatter>(), provider.GetRequiredService<ILogSink>(), model, notifications);
        });
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    internal static ImportMediator CreateMediator(ProcessingOptions options) =>
        new(int.Parse(options.Get("bufferHigh", "16"), CultureInfo.InvariantCulture),
            int.Parse(options.Get("bufferLow", "4"), CultureInfo.InvariantCulture));

    internal static ConsoleSink CreateConsoleSink() => new();

    internal static FileSink CreateFileSink(ProcessingOptions options) =>
        new(options.Get("path", $"logs-{DateTime.Now:yyyyMMdd}.txt"));

    internal static SqliteSink CreateSqliteSink(ProcessingOptions options) =>
        new(options.Get("path", "loghub.sqlite"));

    internal static LegacyDatabaseSink CreateLegacyDatabaseSink(ProcessingOptions options) =>
        new(options.Get("connection", "local"));
}
