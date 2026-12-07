namespace LogHub;

public interface ILogSink
{
    void Write(LogEntry entry, string rendered);
}

public interface ILogSinkFactory
{
    string Name { get; }
    ILogSink Create(ProcessingOptions options);
}