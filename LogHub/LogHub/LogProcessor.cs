namespace LogHub;

public readonly record struct ProcessingCounts(int Written, int Skipped);

internal sealed record PipelineResult(
    ProcessingCounts Counts, int Simple, int Exceptions, int Metrics,
    int ProcessedEvents, int CriticalAlerts, int ObserverFailures);

public sealed class LogProcessor
{
    private readonly ILogParser? _legacyParser;
    private readonly Func<FilterChain> _buildFilters;
    private readonly LogFormatter _formatter;
    private readonly ILogSink _sink;
    private readonly NotificationModel _model;
    private readonly TextWriter _notifications;

    public LogProcessor(SeverityFilter filter, LogFormatter formatter, ILogSink sink)
        : this(() => new FilterChain([filter]), formatter, sink, NotificationModel.Push, TextWriter.Null) { }

    public LogProcessor(ILogParser parser, SeverityFilter filter, LogFormatter formatter, ILogSink sink)
        : this(filter, formatter, sink) => _legacyParser = parser;

    internal LogProcessor(Func<FilterChain> buildFilters, LogFormatter formatter, ILogSink sink,
        NotificationModel model, TextWriter notifications)
    {
        _buildFilters = buildFilters;
        _formatter = formatter;
        _sink = sink;
        _model = model;
        _notifications = notifications;
    }

    public ProcessingCounts Process(IEnumerable<string> lines) =>
        ProcessEntries(lines.Select((_legacyParser ?? new PipeLogParser()).Parse)).Counts;

    public ProcessingCounts Process(ILogImporter importer) =>
        ProcessEntries(new ImportMediator(16, 4).Route(importer)).Counts;

    internal PipelineResult ProcessEntries(IEnumerable<ParsedLine> entries)
    {
        var chain = _buildFilters();
        var text = new TextFormattingVisitor(_formatter);
        var statistics = new StatisticsVisitor();
        var observers = new ProcessingObservers(_notifications);
        var notifications = new PipelineNotifications();
        using var count = Subscribe(observers.Count);
        using var alert = Subscribe(observers.Alert);
        using var write = Subscribe(observers.Write);
        var written = 0;
        var skipped = 0;
        var failures = 0;

        foreach (var parsed in entries)
        {
            if (parsed.IsMetadata)
            {
                continue;
            }

            if (parsed.Entry is not { } entry || !chain.Allows(entry))
            {
                skipped++;
                continue;
            }

            entry.Accept(text);
            _sink.Write(entry, text.Result);
            entry.Accept(statistics);
            written++;
            failures += notifications.Publish(new ProcessedLog(entry, text.Result));
        }

        return new PipelineResult(new(written, skipped), statistics.Simple, statistics.Exceptions, statistics.Metrics,
            observers.Processed, observers.Critical, failures);

        IDisposable Subscribe(Action<ProcessedLog> subscriber) => _model == NotificationModel.Push
            ? notifications.SubscribePush(subscriber)
            : notifications.SubscribePull(read => subscriber(read()));
    }
}
