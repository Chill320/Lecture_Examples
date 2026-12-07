namespace LogHub;

public sealed class ImportMediator
{
    private readonly int _highWatermark;
    private readonly int _lowWatermark;

    public ImportMediator(int highWatermark, int lowWatermark)
    {
        if (highWatermark < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(highWatermark));
        }

        if (lowWatermark < 0 || lowWatermark >= highWatermark)
        {
            throw new ArgumentOutOfRangeException(nameof(lowWatermark));
        }

        _highWatermark = highWatermark;
        _lowWatermark = lowWatermark;
    }

    public int Pauses { get; private set; }
    public int Resumes { get; private set; }

    public IEnumerable<ParsedLine> Route(ILogImporter importer)
    {
        Pauses = 0;
        Resumes = 0;
        var pending = new Queue<ParsedLine>();
        using var source = importer.Import().GetEnumerator();
        var finished = false;

        while (!finished)
        {
            while (pending.Count < _highWatermark)
            {
                if (!source.MoveNext())
                {
                    finished = true;
                    break;
                }

                pending.Enqueue(source.Current);
            }

            if (finished)
            {
                break;
            }

            Pauses++;
            while (pending.Count > _lowWatermark)
            {
                yield return pending.Dequeue();
            }

            Resumes++;
        }

        while (pending.TryDequeue(out var parsed))
        {
            yield return parsed;
        }
    }
}
