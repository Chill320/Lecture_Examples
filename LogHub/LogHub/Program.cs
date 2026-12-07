using Microsoft.Extensions.DependencyInjection;

namespace LogHub;

public static class Program
{
    public const string Name = "LogHub";

    public static int Main(string[] args)
    {
        if (args is ["--graph"])
        {
            GraphDemo.Run();
            return 0;
        }

        if (args.Length is < 1 or > 2)
        {
            Console.Error.WriteLine("Usage: LogHub <log-file-or-memory-text> [config-file] | --graph");
            return 2;
        }

        var options = ProcessingOptions.Load(args.Length == 2 ? args[1] : "loghub.config");
        var importer = CompositionRoot.CreateImporter(options.Source, args[0]);
        using var provider = CompositionRoot.Build(options);
        var processor = provider.GetRequiredService<LogProcessor>();
        var mediator = CompositionRoot.CreateMediator(options);
        var result = processor.ProcessEntries(mediator.Route(importer));
        Console.WriteLine($"Записано: {result.Counts.Written}, пропущено: {result.Counts.Skipped}");
        if (options.Get("pipelineDetails", "false") == "true")
        {
            Console.WriteLine($"Типы: simple={result.Simple}, exception={result.Exceptions}, metric={result.Metrics}");
            Console.WriteLine($"События: processed={result.ProcessedEvents}, critical={result.CriticalAlerts}, errors={result.ObserverFailures}");
            Console.WriteLine($"Поток: paused={mediator.Pauses}, resumed={mediator.Resumes}");
        }
        return 0;
    }
}
