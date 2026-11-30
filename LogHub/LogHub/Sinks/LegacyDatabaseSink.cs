namespace LogHub;

// The teaching demo prints database operations instead of connecting to a database.
public sealed class LegacyDatabaseSink : ILogSink, IDisposable
{
    public LegacyDatabaseSink(string connectionLabel) =>
        Console.WriteLine($"[БД] соединение открыто: {connectionLabel}");

    public void Write(LogEntry entry, string rendered)
    {
        const string statement = "INSERT INTO logs(date, severity, message) VALUES(@d, @s, @m)";
        Console.WriteLine($"[БД] {statement} -> {entry.Timestamp:O}, {entry.Severity}, {rendered}");
    }

    public void Dispose() => Console.WriteLine("[БД] соединение закрыто");
}

public sealed class LegacyDatabaseSinkFactory : ILogSinkFactory
{
    public string Name => "database";
    public ILogSink Create(ProcessingOptions options) => new LegacyDatabaseSink(options.Get("connection", "local"));
}