namespace LogHub;

public readonly record struct ProcessingCounts(int Written, int Skipped);

public sealed class LogProcessor(ILogParser parser, SeverityFilter filter, LogFormatter formatter, ILogSink sink)
{
    public ProcessingCounts Process(IEnumerable<string> lines)
    {
        var written = 0;
        var skipped = 0;
        foreach (var line in lines)
        {
            var parsed = parser.Parse(line);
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