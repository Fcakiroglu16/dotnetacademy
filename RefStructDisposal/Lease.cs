// C# 13 and later: a ref struct may implement an interface such as IDisposable.
public ref struct Lease(string name) : IDisposable
{
    public string Name { get; } = name;

    public void Dispose() => Console.WriteLine($"  lease '{Name}' released");
}
