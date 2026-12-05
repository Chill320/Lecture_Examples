namespace LogHub;

public sealed class ProcessingOptions
{
    private readonly Dictionary<string, string> _values;

    private ProcessingOptions(Dictionary<string, string> values) => _values = values;

    public string Sink => _values["sink"];
    public string MinimumSeverity => _values["minSeverity"];
    public string Format => _values["format"];
    public string Source => Get("source", "pipe");
    internal IReadOnlyDictionary<string, string> Values => _values;

    public string Get(string name, string fallback) => _values.GetValueOrDefault(name, fallback);

    public static ProcessingOptions Load(string path) =>
        Parse(File.Exists(path) ? File.ReadLines(path) : ["sink=console", "minSeverity=Info", "format=plain"]);

    public static ProcessingOptions Parse(IEnumerable<string> lines)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
            {
                continue;
            }

            var pair = line.Split('=', 2);
            if (pair.Length == 2)
            {
                values[pair[0].Trim()] = pair[1].Trim();
            }
        }
        return new(values);
    }
}
