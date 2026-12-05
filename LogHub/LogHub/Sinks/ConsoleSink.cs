namespace LogHub;

public sealed class ConsoleSink : ILogSink
{
    public void Write(LogEntry entry, string rendered)
    {
        var previous = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = entry.Severity is "Error" or "Critical" ? ConsoleColor.Red : ConsoleColor.Gray;
            Console.WriteLine(rendered);
        }
        finally
        {
            Console.ForegroundColor = previous;
        }
    }
}

public sealed class ConsoleSinkFactory : ILogSinkFactory
{
    public string Name => "console";
    public ILogSink Create(ProcessingOptions options) => CompositionRoot.CreateConsoleSink();
}
