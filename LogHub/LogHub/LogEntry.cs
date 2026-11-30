namespace LogHub;

public sealed record LogEntry(
    DateTime Timestamp,
    string Severity,
    string Message,
    IReadOnlyDictionary<string, string>? Fields = null);

public readonly record struct ParsedLine(LogEntry? Entry, bool IsMetadata = false);