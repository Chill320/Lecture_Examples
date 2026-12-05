namespace LogHub;

public sealed record Node(string Name)
{
    public override string ToString() => Name;
}