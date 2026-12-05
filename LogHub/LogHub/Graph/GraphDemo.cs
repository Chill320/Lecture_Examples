namespace LogHub;

internal static class GraphDemo
{
    public static void Run()
    {
        var processor = new Node(nameof(LogProcessor));
        var importer = new Node(nameof(W3cLogImporter));
        var filter = new Node(nameof(SeverityFilter));
        var formatter = new Node(nameof(LogFormatter));
        var sink = new Node(nameof(SqliteSink));
        var parser = new Node(nameof(W3cLogParser));
        var config = new Node(nameof(IConfigService));

        var graph = new ServiceGraph();
        graph.Connect(processor, importer);
        graph.Connect(processor, filter);
        graph.Connect(processor, formatter);
        graph.Connect(processor, sink);
        graph.Connect(importer, parser);
        graph.Connect(filter, config);
        graph.Connect(formatter, config);

        Console.WriteLine($"DFS yield   | {string.Join(" -> ", graph.DepthFirst(processor))}");
        Console.WriteLine($"DFS manual  | {string.Join(" -> ", graph.DepthFirstManual(processor))}");
        Console.WriteLine($"BFS yield   | {string.Join(" -> ", graph.BreadthFirst(processor))}");
        Console.WriteLine($"BFS manual  | {string.Join(" -> ", graph.BreadthFirstManual(processor))}");

        Console.WriteLine("Вложенный обход DFS/BFS:");
        foreach (var service in graph.DepthFirst(processor))
        {
            var dependencies = new List<Node>();
            foreach (var dependency in graph.BreadthFirst(service))
            {
                dependencies.Add(dependency);
            }
            Console.WriteLine($"{service}: {string.Join(", ", dependencies)}");
        }

        Console.WriteLine($"Цикл исходного графа: {(graph.FindCycle().Count == 0 ? "отсутствует" : "найден")}");
        graph.Connect(config, processor);
        Console.WriteLine($"После добавления учебного ребра: {string.Join(" -> ", graph.FindCycle())}");
        Console.WriteLine($"DFS с циклом: {graph.DepthFirst(processor).Count()} уникальных узлов.");
    }
}