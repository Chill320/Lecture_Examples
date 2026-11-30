namespace LogHub;

public sealed class FileSink(string path) : ILogSink, IDisposable
{
    private readonly StreamWriter _writer = new(path, append: true) { AutoFlush = true };

    public void Write(LogEntry entry, string rendered) => _writer.WriteLine(rendered);
    public void Dispose() => _writer.Dispose();
}

public sealed class FileSinkFactory : ILogSinkFactory
{
    public string Name => "file";
    public ILogSink Create(ProcessingOptions options) => new FileSink($"logs-{DateTime.Now:yyyyMMdd}.txt");
}