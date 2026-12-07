using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
public sealed class ServiceGraphTests
{
    private static readonly Node A = new("A");
    private static readonly Node B = new("B");
    private static readonly Node C = new("C");
    private static readonly Node D = new("D");
    private static readonly Node E = new("E");

    [TestMethod]
    public void DepthFirstUsesEdgeInsertionOrder() =>
        CollectionAssert.AreEqual(new[] { A, B, D, C, E }, Example().DepthFirst(A).ToArray());

    [TestMethod]
    public void BreadthFirstReturnsOneLevelAtATime() =>
        CollectionAssert.AreEqual(new[] { A, B, C, D, E }, Example().BreadthFirst(A).ToArray());

    [TestMethod]
    public void NestedForeachEnumeratesIndependently()
    {
        var graph = Example();
        var pairs = new List<string>();
        foreach (var node in graph.DepthFirst(A))
        {
            foreach (var dependency in graph.BreadthFirst(node))
            {
                pairs.Add($"{node}{dependency}");
            }
        }

        CollectionAssert.AreEqual(
            new[] { "AA", "AB", "AC", "AD", "AE", "BB", "BD", "DD", "CC", "CE", "CD", "EE" }, pairs);
    }

    [TestMethod]
    public void CycleTerminatesBothTraversalsAndReportsClosedPath()
    {
        var graph = Example();
        graph.Connect(D, B);

        CollectionAssert.AreEqual(new[] { A, B, D, C, E }, graph.DepthFirst(A).Take(6).ToArray());
        CollectionAssert.AreEqual(new[] { A, B, C, D, E }, graph.BreadthFirst(A).Take(6).ToArray());
        CollectionAssert.AreEqual(new[] { B, D, B }, graph.FindCycle().ToArray());
    }

    [TestMethod]
    public void EmptyGraphDoesNotEmitTheUnknownRoot()
    {
        var graph = new ServiceGraph();

        Assert.IsEmpty(graph.DepthFirst(A).ToArray());
        Assert.IsEmpty(graph.BreadthFirstManual(A).ToArray());
        Assert.IsEmpty(graph.FindCycle().ToArray());
    }

    [TestMethod]
    public void SingleNodeAppearsOnceInAllFourIterators()
    {
        var graph = new ServiceGraph();
        graph.Add(A);

        foreach (var sequence in new[]
                 {
                     graph.DepthFirst(A), graph.BreadthFirst(A),
                     graph.DepthFirstManual(A), graph.BreadthFirstManual(A),
                 })
        {
            CollectionAssert.AreEqual(new[] { A }, sequence.ToArray());
        }
    }

    [TestMethod]
    public void ManualAndYieldSequencesMatchOnCyclicGraph()
    {
        var graph = Example();
        graph.Connect(E, A);

        CollectionAssert.AreEqual(graph.DepthFirst(A).ToArray(), graph.DepthFirstManual(A).ToArray());
        CollectionAssert.AreEqual(graph.BreadthFirst(A).ToArray(), graph.BreadthFirstManual(A).ToArray());
    }

    [TestMethod]
    public void ManualEnumeratorsHaveSeparatePositionsAndSupportReset()
    {
        var sequence = Example().DepthFirstManual(A);
        using var first = sequence.GetEnumerator();
        using var second = sequence.GetEnumerator();

        Assert.ThrowsExactly<InvalidOperationException>(() => _ = first.Current);
        Assert.IsTrue(first.MoveNext());
        Assert.IsTrue(first.MoveNext());
        Assert.AreEqual(B, first.Current);
        Assert.IsTrue(second.MoveNext());
        Assert.AreEqual(A, second.Current);
        first.Reset();
        Assert.ThrowsExactly<InvalidOperationException>(() => _ = first.Current);
        Assert.IsTrue(first.MoveNext());
        Assert.AreEqual(A, first.Current);
    }

    [TestMethod]
    public void SharedDependencyIsNotACycle()
    {
        Assert.IsEmpty(Example().FindCycle().ToArray());
    }

    [TestMethod]
    public void FindsASelfLoopInADisconnectedComponent()
    {
        var graph = Example();
        var isolated = new Node("isolated");
        graph.Connect(isolated, isolated);

        CollectionAssert.AreEqual(new[] { isolated, isolated }, graph.FindCycle().ToArray());
    }

    private static ServiceGraph Example()
    {
        var graph = new ServiceGraph();
        graph.Connect(A, B);
        graph.Connect(A, C);
        graph.Connect(B, D);
        graph.Connect(C, E);
        graph.Connect(C, D);
        return graph;
    }
}