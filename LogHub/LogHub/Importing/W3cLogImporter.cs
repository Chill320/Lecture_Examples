namespace LogHub;

public sealed class W3cLogImporter(string path) : LogImportTemplate
{
    protected override TextReader Open() => File.OpenText(path);
    protected override IEnumerable<string> Read(TextReader source) => ReadLines(source);
    protected override IEnumerable<ParsedLine> Parse(IEnumerable<string> lines) =>
        lines.Select(new W3cLogParser().Parse);
}