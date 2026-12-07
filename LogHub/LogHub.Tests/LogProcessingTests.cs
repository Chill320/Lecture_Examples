using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
public sealed class LogProcessingTests
{
    [TestMethod]
    public void PipeParserKeepsSeparatorsInTheMessage()
    {
        var result = new PipeLogParser().Parse("2026-01-15T10:00:01| Info | started | phase 2 ");
        Assert.IsNotNull(result.Entry);
        Assert.AreEqual(new DateTime(2026, 1, 15, 10, 0, 1), result.Entry.Timestamp);
        Assert.AreEqual("Info", result.Entry.Severity);
        Assert.AreEqual("started | phase 2", result.Entry.Message);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("bad")]
    [DataRow("bad-date|Error|broken")]
    public void PipeParserRejectsMalformedInput(string line) =>
        Assert.IsNull(new PipeLogParser().Parse(line).Entry);

    [TestMethod]
    public void ProcessorRoutesOnlyAcceptedEntriesInInputOrder()
    {
        var sink = new RecordingSink();
        var processor = new LogProcessor(new PipeLogParser(), new SeverityFilter("Info"), new LogFormatter("plain"), sink);

        var counts = processor.Process([
            "2026-01-15T10:00:00|Debug|low",
            "broken",
            "2026-01-15T10:00:01|Info|first",
            "2026-01-15T10:00:02|Error|second",
        ]);

        Assert.AreEqual(new ProcessingCounts(2, 2), counts);
        CollectionAssert.AreEqual(new[] { "2026-01-15 10:00:01 [Info] first", "2026-01-15 10:00:02 [Error] second" }, sink.Output);
    }

    [TestMethod]
    public void RegistryRoutesToTheNamedSinkOnly()
    {
        var left = new RecordingSink();
        var right = new RecordingSink();
        var registry = new SinkRegistry([new RecordingFactory("left", left), new RecordingFactory("right", right)]);
        var sink = registry.Open(ProcessingOptions.Parse(["sink=right"]));

        sink.Write(new SimpleLogEntry(DateTime.UnixEpoch, "Info", "test"), "delivered");

        Assert.IsEmpty(left.Output);
        CollectionAssert.AreEqual(new[] { "delivered" }, right.Output);
    }

    [TestMethod]
    public void RegistryReportsAnUnknownSink()
    {
        var registry = new SinkRegistry([]);
        var error = Assert.ThrowsExactly<NotSupportedException>(
            () => registry.Open(ProcessingOptions.Parse(["sink=unknown"])));
        StringAssert.Contains(error.Message, "unknown");
    }

    [TestMethod]
    public void W3cParserUsesTheLatestColumnOrderAndPreservesExtraFields()
    {
        var parser = new W3cLogParser();
        Assert.IsTrue(parser.Parse("#Fields: date time cs-method cs-uri-stem sc-status time-taken").IsMetadata);
        var first = parser.Parse("2026-02-14 10:00:00 GET /health 200 8").Entry;
        Assert.IsNotNull(first);
        Assert.IsNotNull(first.Fields);
        Assert.AreEqual("8", first.Fields["time-taken"]);
        Assert.AreEqual(DateTimeKind.Utc, first.Timestamp.Kind);

        parser.Parse("#Fields: sc-status c-ip cs-uri-stem time cs-method date");
        var second = parser.Parse("503 192.0.2.8 /api 10:00:01 POST 2026-02-14").Entry;
        Assert.IsNotNull(second);
        Assert.IsNotNull(second.Fields);
        Assert.AreEqual("192.0.2.8", second.Fields["c-ip"]);
        Assert.AreEqual("POST /api 503", second.Message);
        Assert.AreEqual("Error", second.Severity);
    }

    [TestMethod]
    public void W3cMetadataDoesNotAffectCounters()
    {
        var sink = new RecordingSink();
        var processor = new LogProcessor(new W3cLogParser(), new SeverityFilter("Warning"), new LogFormatter("plain"), sink);

        var counts = processor.Process([
            "#Version: 1.0",
            "#Fields: date time cs-method cs-uri-stem sc-status",
            "2026-02-14 10:00:00 GET /health 200",
            "2026-02-14 10:00:01 GET /missing 404",
            "bad entry",
            "2026-02-14 10:00:02 GET /api 503",
        ]);

        Assert.AreEqual(new ProcessingCounts(2, 2), counts);
        CollectionAssert.AreEqual(new[] { "2026-02-14 10:00:01 [Warning] GET /missing 404", "2026-02-14 10:00:02 [Error] GET /api 503" }, sink.Output);
    }

    [TestMethod]
    [DataRow("2026-02-14 10:00:00 GET /health 000")]
    [DataRow("2026-02-30 10:00:00 GET /health 200")]
    [DataRow("2026-02-14 10:00:00 GET /health")]
    public void W3cParserRejectsInvalidEvents(string line)
    {
        var parser = new W3cLogParser();
        parser.Parse("#Fields: date time cs-method cs-uri-stem sc-status");
        Assert.IsNull(parser.Parse(line).Entry);
    }

    [TestMethod]
    public void W3cParserDoesNotReuseAnOldSchemaAfterAnInvalidHeader()
    {
        var parser = new W3cLogParser();
        const string line = "2026-02-14 10:00:00 GET /health 200";
        Assert.IsNull(parser.Parse(line).Entry);

        parser.Parse("#Fields: date time cs-method cs-uri-stem sc-status");
        Assert.IsNotNull(parser.Parse(line).Entry);

        Assert.IsTrue(parser.Parse("#Fields: date time date cs-uri-stem sc-status").IsMetadata);
        Assert.IsNull(parser.Parse(line).Entry);
    }

    private sealed class RecordingSink : ILogSink
    {
        public List<string> Output { get; } = [];
        public void Write(LogEntry entry, string rendered) => Output.Add(rendered);
    }

    private sealed class RecordingFactory(string name, RecordingSink sink) : ILogSinkFactory
    {
        public string Name => name;
        public ILogSink Create(ProcessingOptions options) => sink;
    }
}