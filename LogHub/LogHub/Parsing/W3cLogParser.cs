using System.Globalization;

namespace LogHub;

public sealed class W3cLogParser : ILogParser
{
    private static readonly string[] Required = ["date", "time", "cs-method", "cs-uri-stem", "sc-status"];
    private string[]? _columns;

    public ParsedLine Parse(string line)
    {
        var text = line.Trim();
        if (text.StartsWith("#Fields:", StringComparison.OrdinalIgnoreCase))
        {
            var columns = SplitFields(text["#Fields:".Length..]);
            var names = new HashSet<string>(columns, StringComparer.OrdinalIgnoreCase);
            _columns = names.Count == columns.Length && Required.All(names.Contains) ? columns : null;
            return new(null, IsMetadata: true);
        }

        if (text.StartsWith('#'))
        {
            return new(null, IsMetadata: true);
        }

        var values = SplitFields(text);
        if (_columns is null || values.Length != _columns.Length)
        {
            return default;
        }

        var fields = new Dictionary<string, string>(_columns.Length, StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < _columns.Length; index++)
        {
            fields.Add(_columns[index], values[index]);
        }

        var dateAndTime = $"{fields["date"]} {fields["time"]}";
        if (!DateTime.TryParseExact(dateAndTime, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var timestamp) ||
            !int.TryParse(fields["sc-status"], NumberStyles.None, CultureInfo.InvariantCulture, out var status) ||
            status is < 100 or > 599 || fields["cs-method"] == "-" || fields["cs-uri-stem"] == "-")
        {
            return default;
        }

        var severity = status >= 500 ? "Error" : status >= 400 ? "Warning" : "Info";
        if (fields.GetValueOrDefault("log-level") is "Debug" or "Info" or "Warning" or "Error" or "Critical")
        {
            severity = fields["log-level"];
        }

        var message = FormattableString.Invariant($"{fields["cs-method"]} {fields["cs-uri-stem"]} {status}");
        var stack = fields.GetValueOrDefault("stack-trace");
        LogEntry? entry = fields.GetValueOrDefault("log-kind", "-") switch
        {
            "-" or "simple" => new SimpleLogEntry(timestamp, severity, message, fields),
            "exception" when !string.IsNullOrEmpty(stack) && stack != "-" =>
                new ExceptionLogEntry(timestamp, severity, message, stack, fields),
            "metric" when double.TryParse(fields.GetValueOrDefault("metric-value"), NumberStyles.Float,
                CultureInfo.InvariantCulture, out var value) && double.IsFinite(value) =>
                new MetricLogEntry(timestamp, severity, message, value, fields),
            _ => null,
        };
        return new(entry);
    }

    private static string[] SplitFields(string line) =>
        line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
}