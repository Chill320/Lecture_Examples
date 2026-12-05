namespace LogHub;

public sealed class PipeLogImporter(string path) : LogImportTemplate
{
    protected override TextReader Open() => File.OpenText(path);
    protected override IEnumerable<string> Read(TextReader source) => ReadLines(source);
    protected override IEnumerable<ParsedLine> Parse(IEnumerable<string> lines) =>
        lines.Select(new PipeLogParser().Parse);

    protected override bool Validate(LogEntry entry) => !string.IsNullOrWhiteSpace(entry.Message);
}