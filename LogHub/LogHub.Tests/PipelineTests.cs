using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
public sealed class PipelineTests
{
    private static readonly DateTime Timestamp = new(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void SeverityFilterRejectsDebug()
    {
        var chain = new FilterChain([new SeverityFilter("Info")]);
        Assert.IsFalse(chain.Allows(Simple(severity: "Debug")));
        Assert.IsTrue(chain.Allows(Simple()));
    }

    [TestMethod]
    public void AgeFilterRejectsOldEntriesAndIncludesBoundary()
    {
        var chain = new FilterChain([new AgeFilter(Timestamp, TimeSpan.FromHours(1))]);
        Assert.IsFalse(chain.Allows(new SimpleLogEntry(Timestamp.AddHours(-2), "Info", "old")));
        Assert.IsTrue(chain.Allows(new SimpleLogEntry(Timestamp.AddHours(-1), "Info", "boundary")));
    }

    [TestMethod]
    public void DuplicateFilterComparesFieldsIndependentlyOfColumnOrdering()
    {
        var chain = new FilterChain([new DuplicateFilter()]);
        var entry = Simple();
        Assert.IsTrue(chain.Allows(entry with { Fields = new Dictionary<string, string> { ["a"] = "1", ["b"] = "2" } }));
        Assert.IsFalse(chain.Allows(entry with { Fields = new Dictionary<string, string> { ["b"] = "2", ["a"] = "1" } }));
        Assert.IsTrue(chain.Allows(entry with { Fields = new Dictionary<string, string> { ["a"] = "9", ["b"] = "2" } }));
    }

    [TestMethod]
    public void EmptyConfiguredChainPassesEverything()
    {
        var chain = FilterChain.FromConfiguration(ProcessingOptions.Parse(["filters="]),
            new Dictionary<string, Func<ILogFilter>>());
        Assert.IsTrue(chain.Allows(Simple(severity: "Debug")));
        Assert.IsTrue(chain.Allows(Simple(severity: "Debug")));
    }

    [TestMethod]
    public void ConfigurationOrderChangesWhichEntriesReachLaterFilters()
    {
        var rejected = Simple(severity: "Debug");
        var first = new ProbeFilter();
        var second = new ProbeFilter();
        var levelFirst = Build("severity,probe", first);
        var probeFirst = Build("probe,severity", second);

        Assert.IsFalse(levelFirst.Allows(rejected));
        Assert.IsFalse(probeFirst.Allows(rejected));
        Assert.AreEqual(0, first.Calls);
        Assert.AreEqual(1, second.Calls);

        static FilterChain Build(string order, ProbeFilter probe) =>
            FilterChain.FromConfiguration(ProcessingOptions.Parse([$"filters={order}"]),
                new Dictionary<string, Func<ILogFilter>> { ["severity"] = () => new SeverityFilter("Info"), ["probe"] = () => probe });
    }

    [TestMethod]
    public void DeduplicationBeforeAgeCanSuppressTheFreshOccurrence()
    {
        var old = new SimpleLogEntry(Timestamp.AddHours(-2), "Info", "repeat");
        var fresh = new SimpleLogEntry(Timestamp, "Info", "repeat");
        Assert.AreEqual(1, Accepted("age,duplicate"));
        Assert.AreEqual(0, Accepted("duplicate,age"));

        int Accepted(string order) => new[] { old, fresh }.Count(FilterChain.FromConfiguration(
            ProcessingOptions.Parse([$"filters={order}"]),
            new Dictionary<string, Func<ILogFilter>>
            {
                ["age"] = () => new AgeFilter(Timestamp, TimeSpan.FromHours(1)),
                ["duplicate"] = () => new DuplicateFilter(),
            }).Allows);
    }

    [TestMethod]
    public void AdditionalVisitorSelectsAllThreeOverloads()
    {
        var visitor = new OverloadProbe();
        foreach (var entry in Entries())
        {
            entry.Accept(visitor);
        }

        CollectionAssert.AreEqual(new[] { "simple", "stack", "3.5" }, visitor.Results);
    }

    [TestMethod]
    public void StatisticsVisitorCountsEachConcreteType()
    {
        var visitor = new StatisticsVisitor();
        foreach (var entry in Entries().Append(Simple()))
        {
            entry.Accept(visitor);
        }

        Assert.AreEqual((2, 1, 1), (visitor.Simple, visitor.Exceptions, visitor.Metrics));
    }

    [TestMethod]
    public void FormattingVisitorRendersMessageStackAndMetric()
    {
        var visitor = new TextFormattingVisitor(new LogFormatter("plain"));
        var entries = Entries();

        entries[0].Accept(visitor);
        StringAssert.EndsWith(visitor.Result, "service");
        entries[1].Accept(visitor);
        StringAssert.EndsWith(visitor.Result, "failed [stack: stack]");
        entries[2].Accept(visitor);
        StringAssert.EndsWith(visitor.Result, "latency [value: 3.5]");
    }

    [TestMethod]
    public void DisposedSubscriptionStopsDeliveryAndCanBeDisposedTwice()
    {
        var source = new PipelineNotifications();
        var calls = 0;
        var subscription = source.SubscribePush(_ => calls++);
        source.Publish(new ProcessedLog(Simple(), "one"));
        subscription.Dispose();
        subscription.Dispose();
        source.Publish(new ProcessedLog(Simple(), "two"));
        Assert.AreEqual(1, calls);
    }

    [TestMethod]
    public void FailedObserverDoesNotBlockLaterObserver()
    {
        var source = new PipelineNotifications();
        var delivered = new List<string>();
        using var failure = source.SubscribePush(_ => throw new InvalidOperationException("test failure"));
        using var receiver = source.SubscribePull(read => delivered.Add(read().Rendered));

        Assert.AreEqual(1, source.Publish(new ProcessedLog(Simple(), "delivered")));
        CollectionAssert.AreEqual(new[] { "delivered" }, delivered);
    }

    [TestMethod]
    public void PushAndPullProduceIdenticalPipelineResults()
    {
        var push = Run(NotificationModel.Push);
        var pull = Run(NotificationModel.Pull);

        Assert.AreEqual(push.Result, pull.Result);
        Assert.AreEqual(push.Notifications, pull.Notifications);
        CollectionAssert.AreEqual(push.Output, pull.Output);
        Assert.AreEqual(new ProcessingCounts(3, 2), push.Result.Counts);
        Assert.AreEqual((1, 1, 1), (push.Result.Simple, push.Result.Exceptions, push.Result.Metrics));
        Assert.AreEqual((3, 1, 0), (push.Result.ProcessedEvents, push.Result.CriticalAlerts, push.Result.ObserverFailures));
        StringAssert.Contains(push.Notifications, "ALERT Critical: failed");
    }

    [TestMethod]
    public void MediatorPausesReadingAtHighWatermarkAndResumesBelowIt()
    {
        var importer = new CountingImporter(5);
        var mediator = new ImportMediator(3, 1);
        using var entries = mediator.Route(importer).GetEnumerator();

        Assert.IsTrue(entries.MoveNext());
        Assert.AreEqual((3, 1, 0), (importer.Read, mediator.Pauses, mediator.Resumes));
        Assert.IsTrue(entries.MoveNext());
        Assert.AreEqual(3, importer.Read);
        Assert.IsTrue(entries.MoveNext());
        Assert.AreEqual((5, 2, 1), (importer.Read, mediator.Pauses, mediator.Resumes));
        Assert.IsTrue(entries.MoveNext());
        Assert.IsTrue(entries.MoveNext());
        Assert.IsFalse(entries.MoveNext());
        Assert.AreEqual((2, 2), (mediator.Pauses, mediator.Resumes));
        Assert.IsTrue(importer.Closed);
    }

    [TestMethod]
    public void MediatorClosesImporterIfConsumerStopsEarly()
    {
        var importer = new CountingImporter(10);
        var mediator = new ImportMediator(3, 1);
        Assert.AreEqual(1, mediator.Route(importer).Take(1).Count());
        Assert.AreEqual(3, importer.Read);
        Assert.IsTrue(importer.Closed);
    }

    [TestMethod]
    public void DynamicW3cSchemaProducesTypedRecordsAndRejectsBadMetric()
    {
        var parser = new W3cLogParser();
        Assert.IsTrue(parser.Parse("#Fields: date time cs-method cs-uri-stem sc-status log-kind stack-trace log-level").IsMetadata);
        var exception = parser.Parse("2026-12-07 12:00:00 GET /fault 503 exception Service.Run Critical");
        Assert.IsInstanceOfType<ExceptionLogEntry>(exception.Entry);
        Assert.AreEqual("Critical", exception.Entry.Severity);
        Assert.IsTrue(parser.Parse("#Fields: cs-method sc-status cs-uri-stem time date metric-value log-kind").IsMetadata);
        var metric = parser.Parse("GET 200 /duration 12:00:01 2026-12-07 12.5 metric");
        Assert.IsInstanceOfType<MetricLogEntry>(metric.Entry);
        Assert.AreEqual(12.5, ((MetricLogEntry)metric.Entry).Value);
        Assert.IsNull(parser.Parse("GET 200 /duration 12:00:02 2026-12-07 NaN metric").Entry);
    }

    [TestMethod]
    public void DuplicateStateDoesNotLeakAcrossProcessorRuns()
    {
        var sink = new MemorySink();
        var processor = new LogProcessor(() => new FilterChain([new DuplicateFilter()]),
            new LogFormatter("plain"), sink, NotificationModel.Push, TextWriter.Null);
        var entries = new[] { new ParsedLine(Simple()), new ParsedLine(Simple()) };
        Assert.AreEqual(new ProcessingCounts(1, 1), processor.ProcessEntries(entries).Counts);
        Assert.AreEqual(new ProcessingCounts(1, 1), processor.ProcessEntries(entries).Counts);
    }

    private static SimpleLogEntry Simple(string severity = "Info") => new(Timestamp, severity, "service");

    private static LogEntry[] Entries() =>
        [Simple(), new ExceptionLogEntry(Timestamp, "Critical", "failed", "stack"),
            new MetricLogEntry(Timestamp, "Info", "latency", 3.5)];

    private static (PipelineResult Result, string Notifications, string[] Output) Run(NotificationModel model)
    {
        using var writer = new StringWriter();
        var sink = new MemorySink();
        var processor = new LogProcessor(() => new FilterChain([new SeverityFilter("Info"), new DuplicateFilter()]),
            new LogFormatter("plain"), sink, model, writer);
        var entries = Entries().Append(Simple()).Append(Simple("Debug")).Select(entry => new ParsedLine(entry));
        var result = processor.ProcessEntries(entries);
        return (result, writer.ToString(), sink.Output.ToArray());
    }

    private sealed class OverloadProbe : ILogEntryVisitor
    {
        public List<string> Results { get; } = [];
        public void Visit(SimpleLogEntry entry) => Results.Add("simple");
        public void Visit(ExceptionLogEntry entry) => Results.Add(entry.StackTrace);
        public void Visit(MetricLogEntry entry) => Results.Add(FormattableString.Invariant($"{entry.Value}"));
    }

    private sealed class ProbeFilter : ILogFilter
    {
        public int Calls { get; private set; }

        public bool Allows(LogEntry entry)
        {
            Calls++;
            return true;
        }
    }

    private sealed class MemorySink : ILogSink
    {
        public List<string> Output { get; } = [];
        public void Write(LogEntry entry, string rendered) => Output.Add(rendered);
    }

    private sealed class CountingImporter(int count) : ILogImporter
    {
        public int Read { get; private set; }
        public bool Closed { get; private set; }

        public IEnumerable<ParsedLine> Import()
        {
            try
            {
                for (var index = 0; index < count; index++)
                {
                    Read++;
                    yield return new ParsedLine(Simple());
                }
            }
            finally
            {
                Closed = true;
            }
        }
    }
}
