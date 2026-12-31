using System.Text;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Structural;

/// <summary>Component: lets clients treat files and folders uniformly.</summary>
public abstract class FileSystemNode(string name)
{
    public string Name { get; } = name;

    public abstract long Size { get; }

    public abstract int Count { get; }

    public string Render() => Render(new StringBuilder(), 0).ToString().TrimEnd();

    internal abstract StringBuilder Render(StringBuilder builder, int depth);
}

/// <summary>Leaf.</summary>
public sealed class FileNode(string name, long size) : FileSystemNode(name)
{
    public override long Size { get; } = size;

    public override int Count => 1;

    internal override StringBuilder Render(StringBuilder builder, int depth) =>
        builder.AppendLine($"{new string(' ', depth * 2)}- {Name} ({Size} B)");
}

/// <summary>Composite: delegates to its children.</summary>
public sealed class DirectoryNode(string name) : FileSystemNode(name)
{
    private readonly List<FileSystemNode> _children = [];

    public IReadOnlyList<FileSystemNode> Children => _children;

    public override long Size => _children.Sum(c => c.Size);

    public override int Count => _children.Sum(c => c.Count);

    public DirectoryNode Add(FileSystemNode node)
    {
        _children.Add(node);
        return this;
    }

    public bool Remove(FileSystemNode node) => _children.Remove(node);

    internal override StringBuilder Render(StringBuilder builder, int depth)
    {
        builder.AppendLine($"{new string(' ', depth * 2)}+ {Name}/ ({Size} B)");
        foreach (var child in _children)
        {
            child.Render(builder, depth + 1);
        }

        return builder;
    }
}

public sealed class CompositeDemo : IPatternDemo
{
    public string Name => "Composite";

    public PatternCategory Category => PatternCategory.Structural;

    public bool IsGangOfFour => true;

    public string Intent => "Compose objects into tree structures and let clients treat individual objects and compositions uniformly.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var root = new DirectoryNode("src")
            .Add(new FileNode("Program.cs", 1200))
            .Add(new DirectoryNode("Domain")
                .Add(new FileNode("Order.cs", 3400))
                .Add(new FileNode("Customer.cs", 2100)))
            .Add(new DirectoryNode("Infrastructure")
                .Add(new FileNode("Repository.cs", 2800)));

        output.WriteLine(root.Render());
        output.WriteLine($"Total: {root.Count} files, {root.Size} bytes (same Size call for files and folders).");
        return Task.CompletedTask;
    }
}
