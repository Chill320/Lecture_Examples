namespace LogHub;

public abstract class LogImportTemplate : ILogImporter
{
    public IEnumerable<ParsedLine> Import()
    {
        using var source = Open();
        try
        {
            foreach (var parsed in Parse(Read(source)))
            {
                yield return parsed.Entry is { } entry && !Validate(entry) ? default : parsed;
            }
        }
        finally
        {
            Close(source);
        }
    }

    protected abstract TextReader Open();
    protected abstract IEnumerable<string> Read(TextReader source);
    protected abstract IEnumerable<ParsedLine> Parse(IEnumerable<string> lines);
    protected virtual bool Validate(LogEntry entry) => true;
    protected virtual void Close(TextReader source) => source.Close();

    protected static IEnumerable<string> ReadLines(TextReader source)
    {
        while (source.ReadLine() is { } line)
        {
            yield return line;
        }
    }
}