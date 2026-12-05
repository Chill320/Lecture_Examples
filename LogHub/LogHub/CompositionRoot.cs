using Microsoft.Extensions.DependencyInjection;

namespace LogHub;

internal static class CompositionRoot
{
    public static ServiceProvider Build(ProcessingOptions options)
    {
        var parserType = options.Source switch
        {
            "w3c" => typeof(W3cLogParser),
            "pipe" => typeof(PipeLogParser),
            _ => throw new NotSupportedException($"Формат источника '{options.Source}' не поддерживается"),
        };
        var registry = SinkRegistry.Discover(typeof(CompositionRoot).Assembly);
        var services = new ServiceCollection();
        services.AddSingleton<IConfigService>(_ => new ConfigService(options.Values));
        services.AddSingleton(typeof(ILogParser), parserType);
        services.AddSingleton<ILogSink>(_ => registry.Open(options));
        services.AddSingleton<SeverityFilter>();
        services.AddSingleton<LogFormatter>();
        services.AddSingleton<LogProcessor>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    internal static ConsoleSink CreateConsoleSink() => new();

    internal static FileSink CreateFileSink(ProcessingOptions options) =>
        new(options.Get("path", $"logs-{DateTime.Now:yyyyMMdd}.txt"));

    internal static SqliteSink CreateSqliteSink(ProcessingOptions options) =>
        new(options.Get("path", "loghub.sqlite"));

    internal static LegacyDatabaseSink CreateLegacyDatabaseSink(ProcessingOptions options) =>
        new(options.Get("connection", "local"));
}
