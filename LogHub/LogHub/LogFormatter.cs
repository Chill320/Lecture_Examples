namespace LogHub;

public sealed class LogFormatter(string format)
{
    public LogFormatter(IConfigService config) : this(config.GetValue("format")) { }

    public string Format(LogEntry entry) => FormatMessage(entry, entry.Message);

    internal string FormatMessage(LogEntry entry, string message) => format switch
    {
        "plain" => $"{entry.Timestamp:yyyy-MM-dd HH:mm:ss} [{entry.Severity}] {message}",
        "json" => $"{{\"date\":\"{entry.Timestamp:O}\",\"level\":\"{entry.Severity.ToLowerInvariant()}\",\"message\":\"{EscapeLegacyQuotes(message)}\"}}",
        "csv" => $"{entry.Timestamp:O};{entry.Severity};{message}",
        _ => message,
    };

    // The legacy output escaped quotes only. Its byte-level format is part of the comparison.
    private static string EscapeLegacyQuotes(string message) => message.Replace("\"", "\\\"", StringComparison.Ordinal);
}
