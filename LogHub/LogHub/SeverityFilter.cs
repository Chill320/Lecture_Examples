namespace LogHub;

public sealed class SeverityFilter(string minimum) : ILogFilter
{
    public SeverityFilter(IConfigService config) : this(config.GetValue("minSeverity")) { }

    private readonly int _minimum = Rank(minimum);

    public bool Allows(LogEntry entry) => Rank(entry.Severity) >= _minimum;

    private static int Rank(string severity) => severity switch
    {
        "Debug" => 0,
        "Warning" => 2,
        "Error" => 3,
        "Critical" => 4,
        _ => 1,
    };
}
