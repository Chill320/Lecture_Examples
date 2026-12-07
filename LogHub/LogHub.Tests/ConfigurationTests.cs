using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
[DoNotParallelize]
public sealed class ClassicConfigOrderTests
{
    private const string SharedKey = "order-demo-output";

    [TestMethod]
    public void Order01_WritesSharedValue()
    {
        IConfigService config = ClassicConfigService.Instance();
        config.SetValue(SharedKey, "file");
        Assert.AreEqual("file", config.GetValue(SharedKey));
    }

    [TestMethod]
#if !RUN_SINGLETON_ORDER_DEMO
    [Ignore("Демонстрация утечки состояния: тест проходит после Order01 и падает в новом процессе при отдельном запуске.")]
#endif
    public void Order02_ReadsValueWrittenByOtherTest()
    {
        Assert.AreEqual("file", ClassicConfigService.Instance().GetValue(SharedKey));
    }
}

[TestClass]
public sealed class ConfigurationTests
{
    [TestMethod]
    public void ClassicAccessReturnsTheSameInstance()
    {
        Assert.AreSame(ClassicConfigService.Instance(), ClassicConfigService.Instance());
    }

    [TestMethod]
    public void LazyAccessReturnsTheSameInstanceAndRetainsValues()
    {
        IConfigService first = LazyConfigService.Instance();
        IConfigService second = LazyConfigService.Instance();
        const string key = "lazy-round-trip";
        first.SetValue(key, "Warning");

        Assert.AreSame(first, second);
        Assert.AreEqual("Warning", second.GetValue(key));
    }

    [TestMethod]
    public void IndependentConfigInstancesHaveSeparateValues()
    {
        IConfigService first = new ConfigService();
        IConfigService second = new ConfigService();
        first.SetValue("profile", "file");
        second.SetValue("profile", "console");

        Assert.AreEqual("file", first.GetValue("profile"));
        Assert.AreEqual("console", second.GetValue("profile"));
    }

    [TestMethod]
    public void ContainerSharesWithinOneProviderAndIsolatesDifferentProviders()
    {
        var services = new ServiceCollection().AddSingleton<IConfigService, ConfigService>();
        using var first = services.BuildServiceProvider();
        using var second = services.BuildServiceProvider();
        var a = first.GetRequiredService<IConfigService>();
        var b = second.GetRequiredService<IConfigService>();
        a.SetValue("profile", "file");

        Assert.AreSame(a, first.GetRequiredService<IConfigService>());
        Assert.AreNotSame(a, b);
        Assert.ThrowsExactly<KeyNotFoundException>(() => b.GetValue("profile"));
        b.SetValue("profile", "console");
        Assert.AreEqual("file", a.GetValue("profile"));
        Assert.AreEqual("console", b.GetValue("profile"));
    }

    [TestMethod]
    public void FilterAndFormatterAcceptAConfigSuppliedByTheCaller()
    {
        IConfigService config = new ConfigService();
        config.SetValue("minSeverity", "Warning");
        config.SetValue("format", "csv");
        var entry = new SimpleLogEntry(DateTime.UnixEpoch, "Info", "started");

        Assert.IsFalse(new SeverityFilter(config).Allows(entry));
        StringAssert.EndsWith(new LogFormatter(config).Format(entry), ";Info;started");
    }
}
