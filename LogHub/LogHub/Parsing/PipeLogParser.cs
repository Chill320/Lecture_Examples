using System.Globalization;

namespace LogHub;

public sealed class PipeLogParser : ILogParser
{
    public ParsedLine Parse(string line)
    {
        var fields = line.Split('|', 3);
        if (fields.Length != 3 ||
            !DateTime.TryParse(fields[0], CultureInfo.InvariantCulture, DateTimeStyles.None, out var timestamp))
        {
            return default;
        }

        return new(new SimpleLogEntry(timestamp, fields[1].Trim(), fields[2].Trim()));
    }
}