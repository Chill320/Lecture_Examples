namespace LogHub;

public interface ILogImporter
{
    IEnumerable<ParsedLine> Import();
}