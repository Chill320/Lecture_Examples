namespace LogHub;

public abstract record LogEntry(
    DateTime Timestamp,
    string Severity,
    string Message,
    IReadOnlyDictionary<string, string>? Fields)
{
    public abstract void Accept(ILogEntryVisitor visitor);
}

public sealed record SimpleLogEntry(
    DateTime Timestamp, string Severity, string Message, IReadOnlyDictionary<string, string>? Fields = null)
    : LogEntry(Timestamp, Severity, Message, Fields)
{
    public override void Accept(ILogEntryVisitor visitor) => visitor.Visit(this);
}

public sealed record ExceptionLogEntry(
    DateTime Timestamp, string Severity, string Message, string StackTrace,
    IReadOnlyDictionary<string, string>? Fields = null)
    : LogEntry(Timestamp, Severity, Message, Fields)
{
    public override void Accept(ILogEntryVisitor visitor) => visitor.Visit(this);
}

public sealed record MetricLogEntry(
    DateTime Timestamp, string Severity, string Message, double Value,
    IReadOnlyDictionary<string, string>? Fields = null)
    : LogEntry(Timestamp, Severity, Message, Fields)
{
    public override void Accept(ILogEntryVisitor visitor) => visitor.Visit(this);
}

public readonly record struct ParsedLine(LogEntry? Entry, bool IsMetadata = false);
