using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
public sealed class SmokeTests
{
    [TestMethod]
    public void TestProjectReferencesLogHub() => Assert.AreEqual("LogHub", Program.Name);
}
