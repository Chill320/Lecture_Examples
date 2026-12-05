using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
public sealed class ImportTests
{
    private const string Valid = "2026-02-14T10:00:00|Info|started";
    private const string BlankMessage = "2026-02-14T10:00:00|Info|  ";
    private const string W3cHeader = "#Fields: date time cs-method cs-uri-stem sc-status";
    private const string W3cRow = "2026-02-14 10:00:00 GET /health 200";

    [TestMethod]
    public void StrategyCanBeReplacedAtRuntime()
    {
        var sink = new RecordingSink();
        var processor = new LogProcessor(new SeverityFilter("Info"), new LogFormatter("plain"), sink);
        ILogImporter source = new InMemoryLogImporter(Valid);
        var first = processor.Process(source);
        source = new InMemoryLogImporter("bad");
        var second = processor.Process(source);

        Assert.AreEqual(new ProcessingCounts(1, 0), first);
        Assert.AreEqual(new ProcessingCounts(0, 1), second);
        CollectionAssert.AreEqual(new[] { "started" }, sink.Messages);
    }

    [TestMethod]
    public void TwoDifferentImporterTypesCanFeedTheSameProcessor()
    {
        WithLog(W3cHeader + "\n" + W3cRow, path =>
        {
            var sink = new RecordingSink();
            var processor = new LogProcessor(new SeverityFilter("Info"), new LogFormatter("plain"), sink);

            Assert.AreEqual(new ProcessingCounts(1, 0), processor.Process(new W3cLogImporter(path)));
            Assert.AreEqual(new ProcessingCounts(1, 0), processor.Process(new InMemoryLogImporter(Valid)));
            CollectionAssert.AreEqual(new[] { "GET /health 200", "started" }, sink.Messages);
        });
    }

    [TestMethod]
    public void TemplateRunsOpenReadParseValidationCloseDisposeInOrder()
    {
        var importer = new ImportSpy();

        Assert.IsNotNull(importer.Import().Single().Entry);
        CollectionAssert.AreEqual(
            new[] { "open", "read", "parse", "validate", "close", "dispose" }, importer.Calls);
    }

    [TestMethod]
    public void TemplateClosesAndDisposesWhenIterationStopsEarly()
    {
        var importer = new ImportSpy();

        Assert.IsNotNull(importer.Import().First().Entry);
        CollectionAssert.AreEqual(new[] { "close", "dispose" }, importer.Calls.TakeLast(2).ToArray());
    }

    [TestMethod]
    public void TemplateClosesAndDisposesWhenParsingThrows()
    {
        var importer = new ImportSpy(throwOnParse: true);

        Assert.ThrowsExactly<InvalidDataException>(() => importer.Import().ToArray());
        CollectionAssert.AreEqual(new[] { "close", "dispose" }, importer.Calls.TakeLast(2).ToArray());
    }

    [TestMethod]
    public void DefaultHookPreservesParsedRecords()
    {
        var entry = new InMemoryLogImporter(BlankMessage).Import().Single().Entry;

        Assert.IsNotNull(entry);
        Assert.AreEqual(string.Empty, entry.Message);
    }

    [TestMethod]
    public void OverriddenHookRejectsOnlyTheBlankMessage()
    {
        WithLog(Valid + "\n" + BlankMessage, path =>
        {
            var records = new PipeLogImporter(path).Import().ToArray();

            Assert.AreEqual("started", records[0].Entry?.Message);
            Assert.IsNull(records[1].Entry);
        });
    }

    [TestMethod]
    public void W3cImportChangesSchemaInsideOneFile()
    {
        const string second = "#Fields: sc-status c-ip cs-uri-stem time cs-method date\n503 192.0.2.8 /api 10:00:01 POST 2026-02-14";
        WithLog(W3cHeader + "\n" + W3cRow + "\n" + second, path =>
        {
            var records = new W3cLogImporter(path).Import().ToArray();

            Assert.IsTrue(records[0].IsMetadata);
            Assert.AreEqual("GET /health 200", records[1].Entry?.Message);
            Assert.IsTrue(records[2].IsMetadata);
            Assert.AreEqual("192.0.2.8", records[3].Entry?.Fields?["c-ip"]);
            Assert.AreEqual("Error", records[3].Entry?.Severity);
        });
    }

    [TestMethod]
    public void ReenumeratingW3cStartsWithoutAStaleSchema()
    {
        WithLog(W3cRow + "\n" + W3cHeader + "\n" + W3cRow, path =>
        {
            var entries = new W3cLogImporter(path).Import();
            Assert.IsNull(entries.ToArray()[0].Entry);
            Assert.IsNull(entries.ToArray()[0].Entry);
            Assert.IsNotNull(entries.Last().Entry);
        });
    }

    [TestMethod]
    public void EmptyMemorySourceReturnsNoEvents()
    {
        Assert.IsEmpty(new InMemoryLogImporter(string.Empty).Import().ToArray());
    }

    private static void WithLog(string text, Action<string> test)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, text);
            test(path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private sealed class RecordingSink : ILogSink
    {
        public List<string> Messages { get; } = [];
        public void Write(LogEntry entry, string rendered) => Messages.Add(entry.Message);
    }

    private sealed class ImportSpy(bool throwOnParse = false) : LogImportTemplate
    {
        public List<string> Calls { get; } = [];

        protected override TextReader Open()
        {
            Calls.Add("open");
            return new ReaderSpy(Calls);
        }

        protected override IEnumerable<string> Read(TextReader source)
        {
            Calls.Add("read");
            return [Valid];
        }

        protected override IEnumerable<ParsedLine> Parse(IEnumerable<string> lines)
        {
            Calls.Add("parse");
            if (throwOnParse)
            {
                throw new InvalidDataException();
            }

            return lines.Select(new PipeLogParser().Parse);
        }

        protected override bool Validate(LogEntry entry)
        {
            Calls.Add("validate");
            return true;
        }
    }

    private sealed class ReaderSpy(List<string> calls) : TextReader
    {
        public override void Close() => calls.Add("close");

        protected override void Dispose(bool disposing)
        {
            calls.Add("dispose");
            base.Dispose(disposing);
        }
    }
}