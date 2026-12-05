using Microsoft.Extensions.DependencyInjection;

namespace LogHub;

public static class Program
{
    public const string Name = "LogHub";

    public static int Main(string[] args)
    {
        if (args.Length is < 1 or > 2)
        {
            Console.Error.WriteLine("Usage: LogHub <log-file> [config-file]");
            return 2;
        }

        var options = ProcessingOptions.Load(args.Length == 2 ? args[1] : "loghub.config");
        using var provider = CompositionRoot.Build(options);
        var processor = provider.GetRequiredService<LogProcessor>();
        var counts = processor.Process(File.ReadLines(args[0]));
        Console.WriteLine($"Записано: {counts.Written}, пропущено: {counts.Skipped}");
        return 0;
    }
}
