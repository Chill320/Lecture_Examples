namespace LogHub;

public interface ILogParser
{
    ParsedLine Parse(string line);
}