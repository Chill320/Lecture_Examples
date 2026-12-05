namespace LogHub;

public sealed class LogFormatter(string format)
{
    public LogFormatter(IConfigService config) : this(config.GetValue("format")) { }

    public string Format(LogEntry entry) => format switch
    {
        "plain" => $"{entry.Timestamp:yyyy-MM-dd HH:mm:ss} [{entry.Severity}] {entry.Message}",
        "json" => $"{{\"date\":\"{entry.Timestamp:O}\",\"level\":\"{entry.Severity.ToLowerInvariant()}\",\"message\":\"{EscapeLegacyQuotes(entry.Message)}\"}}",
        "csv" => $"{entry.Timestamp:O};{entry.Severity};{entry.Message}",
        _ => entry.Message,
    };

    // The legacy output escaped quotes only. Its byte-level format is part of the comparison.
    private static string EscapeLegacyQuotes(string message) => message.Replace("\"", "\\\"", StringComparison.Ordinal);
}
