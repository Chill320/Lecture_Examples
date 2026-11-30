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
        ILogParser parser = options.Source switch
        {
            "w3c" => new W3cLogParser(),
            "pipe" => new PipeLogParser(),
            _ => throw new NotSupportedException($"Формат источника '{options.Source}' не поддерживается"),
        };

        var sink = SinkRegistry.Discover(typeof(Program).Assembly).Open(options);
        ProcessingCounts counts;
        using (sink as IDisposable)
        {
            var processor = new LogProcessor(parser, new SeverityFilter(options.MinimumSeverity),
                new LogFormatter(options.Format), sink);
            counts = processor.Process(File.ReadLines(args[0]));
        }
        Console.WriteLine($"Записано: {counts.Written}, пропущено: {counts.Skipped}");
        return 0;
    }
}