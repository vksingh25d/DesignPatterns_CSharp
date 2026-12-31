using System.IO.Compression;
using System.Text;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Structural;

/// <summary>Component interface shared by the real object and its decorators.</summary>
public interface IDataStore
{
    void Write(string data);

    string Read();
}

/// <summary>Concrete component.</summary>
public sealed class InMemoryDataStore : IDataStore
{
    public string RawContent { get; private set; } = string.Empty;

    public void Write(string data) => RawContent = data;

    public string Read() => RawContent;
}

/// <summary>Base decorator: forwards everything to the wrapped component.</summary>
public abstract class DataStoreDecorator(IDataStore inner) : IDataStore
{
    protected IDataStore Inner { get; } = inner;

    public virtual void Write(string data) => Inner.Write(data);

    public virtual string Read() => Inner.Read();
}

public sealed class CompressionDecorator(IDataStore inner) : DataStoreDecorator(inner)
{
    public override void Write(string data)
    {
        using var buffer = new MemoryStream();
        using (var gzip = new GZipStream(buffer, CompressionLevel.SmallestSize))
        {
            gzip.Write(Encoding.UTF8.GetBytes(data));
        }

        base.Write(Convert.ToBase64String(buffer.ToArray()));
    }

    public override string Read()
    {
        using var gzip = new GZipStream(new MemoryStream(Convert.FromBase64String(base.Read())), CompressionMode.Decompress);
        using var reader = new StreamReader(gzip, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}

/// <summary>Toy reversible cipher (XOR) to keep the example dependency-free. Not real encryption.</summary>
public sealed class XorEncryptionDecorator(IDataStore inner, byte key) : DataStoreDecorator(inner)
{
    public override void Write(string data) => base.Write(Convert.ToBase64String(Xor(Encoding.UTF8.GetBytes(data))));

    public override string Read() => Encoding.UTF8.GetString(Xor(Convert.FromBase64String(base.Read())));

    private byte[] Xor(byte[] bytes) => bytes.Select(b => (byte)(b ^ key)).ToArray();
}

public sealed class AuditDecorator(IDataStore inner, ICollection<string> auditLog) : DataStoreDecorator(inner)
{
    public override void Write(string data)
    {
        auditLog.Add($"write {data.Length} chars");
        base.Write(data);
    }

    public override string Read()
    {
        var data = base.Read();
        auditLog.Add($"read {data.Length} chars");
        return data;
    }
}

public sealed class DecoratorDemo : IPatternDemo
{
    public string Name => "Decorator";

    public PatternCategory Category => PatternCategory.Structural;

    public bool IsGangOfFour => true;

    public string Intent => "Attach additional responsibilities to an object dynamically, as a flexible alternative to subclassing.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var raw = new InMemoryDataStore();
        var audit = new List<string>();
        IDataStore store = new AuditDecorator(new CompressionDecorator(new XorEncryptionDecorator(raw, key: 0x5A)), audit);

        var payload = string.Concat(Enumerable.Repeat("customer-record;", 20));
        store.Write(payload);

        output.WriteLine($"Original: {payload.Length} chars, stored: {raw.RawContent.Length} chars (compressed, then encrypted).");
        output.WriteLine($"Round trip intact: {store.Read() == payload}");
        output.WriteLine($"Audit log: {string.Join(" | ", audit)}");
        return Task.CompletedTask;
    }
}
