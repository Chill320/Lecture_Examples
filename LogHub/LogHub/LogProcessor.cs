namespace LogHub;

public readonly record struct ProcessingCounts(int Written, int Skipped);

public sealed class LogProcessor(SeverityFilter filter, LogFormatter formatter, ILogSink sink)
{
    private readonly ILogParser? _legacyParser;

    public LogProcessor(ILogParser parser, SeverityFilter filter, LogFormatter formatter, ILogSink sink)
        : this(filter, formatter, sink) => _legacyParser = parser;

    public ProcessingCounts Process(IEnumerable<string> lines) =>
        ProcessEntries(lines.Select((_legacyParser ?? new PipeLogParser()).Parse));

    public ProcessingCounts Process(ILogImporter importer) => ProcessEntries(importer.Import());

    private ProcessingCounts ProcessEntries(IEnumerable<ParsedLine> entries)
    {
        var written = 0;
        var skipped = 0;
        foreach (var parsed in entries)
        {
            if (parsed.IsMetadata)
            {
                continue;
            }

            if (parsed.Entry is not { } entry || !filter.Allows(entry))
            {
                skipped++;
                continue;
            }

            sink.Write(entry, formatter.Format(entry));
            written++;
        }

        return new(written, skipped);
    }
}