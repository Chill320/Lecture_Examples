namespace LogHub;

public interface ILogEntryVisitor
{
    void Visit(SimpleLogEntry entry);
    void Visit(ExceptionLogEntry entry);
    void Visit(MetricLogEntry entry);
}

internal sealed class TextFormattingVisitor(LogFormatter formatter) : ILogEntryVisitor
{
    public string Result { get; private set; } = "";

    public void Visit(SimpleLogEntry entry) => Result = formatter.Format(entry);
    public void Visit(ExceptionLogEntry entry) =>
        Result = formatter.FormatMessage(entry, $"{entry.Message} [stack: {entry.StackTrace}]");
    public void Visit(MetricLogEntry entry) =>
        Result = formatter.FormatMessage(entry, FormattableString.Invariant($"{entry.Message} [value: {entry.Value}]"));
}

public sealed class StatisticsVisitor : ILogEntryVisitor
{
    public int Simple { get; private set; }
    public int Exceptions { get; private set; }
    public int Metrics { get; private set; }

    public void Visit(SimpleLogEntry entry) => Simple++;
    public void Visit(ExceptionLogEntry entry) => Exceptions++;
    public void Visit(MetricLogEntry entry) => Metrics++;
}
