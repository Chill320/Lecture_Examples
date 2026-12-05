using System.Collections;

namespace LogHub;

public sealed class ServiceGraph
{
    private readonly Dictionary<Node, List<Node>> _dependencies = [];

    public void Add(Node service) => _dependencies.TryAdd(service, []);

    public void Connect(Node service, Node dependency)
    {
        Add(service);
        Add(dependency);
        if (!_dependencies[service].Contains(dependency))
        {
            _dependencies[service].Add(dependency);
        }
    }

    public IEnumerable<Node> DepthFirst(Node root) => Traverse(root, depthFirst: true);
    public IEnumerable<Node> BreadthFirst(Node root) => Traverse(root, depthFirst: false);
    public IEnumerable<Node> DepthFirstManual(Node root) => new ManualTraversal(this, root, depthFirst: true);
    public IEnumerable<Node> BreadthFirstManual(Node root) => new ManualTraversal(this, root, depthFirst: false);

    public IReadOnlyList<Node> FindCycle()
    {
        var complete = new HashSet<Node>();
        var active = new HashSet<Node>();
        var path = new List<Node>();
        var pending = new Stack<(Node Node, bool Leaving)>();

        foreach (var root in _dependencies.Keys)
        {
            pending.Push((root, false));
            while (pending.TryPop(out var frame))
            {
                var node = frame.Node;
                if (frame.Leaving)
                {
                    path.RemoveAt(path.Count - 1);
                    active.Remove(node);
                    complete.Add(node);
                    continue;
                }

                if (complete.Contains(node))
                {
                    continue;
                }

                if (!active.Add(node))
                {
                    return [.. path.Skip(path.IndexOf(node)), node];
                }

                path.Add(node);
                pending.Push((node, true));
                foreach (var dependency in _dependencies[node].AsEnumerable().Reverse())
                {
                    pending.Push((dependency, false));
                }
            }
        }

        return [];
    }

    private IEnumerable<Node> Traverse(Node root, bool depthFirst)
    {
        var traversal = new Traversal(this, root, depthFirst);
        while (traversal.Next() is { } node)
        {
            yield return node;
        }
    }

    private sealed class Traversal
    {
        private readonly ServiceGraph _graph;
        private readonly bool _depthFirst;
        private readonly LinkedList<Node> _pending = [];
        private readonly HashSet<Node> _visited = [];

        public Traversal(ServiceGraph graph, Node root, bool depthFirst)
        {
            _graph = graph;
            _depthFirst = depthFirst;
            if (graph._dependencies.ContainsKey(root))
            {
                _pending.AddFirst(root);
            }
        }

        public Node? Next()
        {
            while (_pending.First is { } first)
            {
                var node = first.Value;
                _pending.RemoveFirst();
                if (!_visited.Add(node))
                {
                    continue;
                }

                var dependencies = _graph._dependencies[node];
                if (_depthFirst)
                {
                    for (var index = dependencies.Count - 1; index >= 0; index--)
                    {
                        _pending.AddFirst(dependencies[index]);
                    }
                }
                else
                {
                    foreach (var dependency in dependencies)
                    {
                        _pending.AddLast(dependency);
                    }
                }

                return node;
            }

            return null;
        }
    }

    private sealed class ManualTraversal(ServiceGraph graph, Node root, bool depthFirst) : IEnumerable<Node>
    {
        public IEnumerator<Node> GetEnumerator() => new Enumerator(graph, root, depthFirst);
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class Enumerator(ServiceGraph graph, Node root, bool depthFirst) : IEnumerator<Node>
    {
        private Traversal? _traversal = new(graph, root, depthFirst);
        private Node? _current;

        public Node Current => _current ?? throw new InvalidOperationException();
        object IEnumerator.Current => Current;

        public bool MoveNext()
        {
            _current = _traversal?.Next();
            return _current is not null;
        }

        public void Reset()
        {
            ObjectDisposedException.ThrowIf(_traversal is null, this);
            _traversal = new Traversal(graph, root, depthFirst);
            _current = null;
        }

        public void Dispose()
        {
            _traversal = null;
            _current = null;
        }
    }
}