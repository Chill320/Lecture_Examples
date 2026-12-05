namespace LogHub;

public sealed class InMemoryLogImporter(string text) : LogImportTemplate
{
    protected override TextReader Open() => new StringReader(text);
    protected override IEnumerable<string> Read(TextReader source) => ReadLines(source);
    protected override IEnumerable<ParsedLine> Parse(IEnumerable<string> lines) =>
        lines.Select(new PipeLogParser().Parse);
}