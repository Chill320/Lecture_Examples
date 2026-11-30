using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace LogHub;

public sealed class SqliteSink : ILogSink, IDisposable
{
    private readonly SqliteConnection _connection;

    public SqliteSink(string path)
    {
        _connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
        try
        {
            _connection.Open();
            using var command = _connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS logs (
                    id INTEGER PRIMARY KEY,
                    timestamp TEXT NOT NULL,
                    severity TEXT NOT NULL,
                    message TEXT NOT NULL,
                    rendered TEXT NOT NULL,
                    fields_json TEXT NOT NULL
                )
                """;
            command.ExecuteNonQuery();
        }
        catch
        {
            _connection.Dispose();
            throw;
        }
    }

    public void Write(LogEntry entry, string rendered)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = """
            INSERT INTO logs(timestamp, severity, message, rendered, fields_json)
            VALUES ($timestamp, $severity, $message, $rendered, $fields)
            """;
        command.Parameters.AddWithValue("$timestamp", entry.Timestamp.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$severity", entry.Severity);
        command.Parameters.AddWithValue("$message", entry.Message);
        command.Parameters.AddWithValue("$rendered", rendered);
        command.Parameters.AddWithValue("$fields", JsonSerializer.Serialize(entry.Fields));
        command.ExecuteNonQuery();
    }

    public void Dispose() => _connection.Dispose();
}

public sealed class SqliteSinkFactory : ILogSinkFactory
{
    public string Name => "sqlite";
    public ILogSink Create(ProcessingOptions options) => new SqliteSink(options.Get("path", "loghub.sqlite"));
}