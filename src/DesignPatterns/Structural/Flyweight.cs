using DesignPatterns.Abstractions;

namespace DesignPatterns.Structural;

/// <summary>Flyweight: intrinsic, shareable, immutable state.</summary>
public sealed class TreeType(string species, string color, string texture)
{
    public string Species { get; } = species;

    public string Color { get; } = color;

    public string Texture { get; } = texture;

    public string Draw(int x, int y) => $"{Species} ({Color}) at ({x},{y})";
}

/// <summary>Flyweight factory: returns an existing flyweight when one with the same intrinsic state exists.</summary>
public sealed class TreeTypeFactory
{
    private readonly Dictionary<(string, string, string), TreeType> _cache = [];

    public int CachedCount => _cache.Count;

    public TreeType Get(string species, string color, string texture)
    {
        var key = (species, color, texture);
        if (!_cache.TryGetValue(key, out var type))
        {
            type = new TreeType(species, color, texture);
            _cache[key] = type;
        }

        return type;
    }
}

/// <summary>Context: extrinsic state (position) plus a reference to a shared flyweight.</summary>
public readonly record struct Tree(int X, int Y, TreeType Type)
{
    public string Draw() => Type.Draw(X, Y);
}

public sealed class Forest(TreeTypeFactory factory)
{
    private readonly List<Tree> _trees = [];

    public int TreeCount => _trees.Count;

    public IReadOnlyList<Tree> Trees => _trees;

    public void Plant(int x, int y, string species, string color, string texture) =>
        _trees.Add(new Tree(x, y, factory.Get(species, color, texture)));
}

public sealed class FlyweightDemo : IPatternDemo
{
    public string Name => "Flyweight";

    public PatternCategory Category => PatternCategory.Structural;

    public bool IsGangOfFour => true;

    public string Intent => "Use sharing to support large numbers of fine-grained objects efficiently.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var factory = new TreeTypeFactory();
        var forest = new Forest(factory);
        var random = new Random(42);
        string[] species = ["Oak", "Pine", "Birch"];

        for (var i = 0; i < 10_000; i++)
        {
            var name = species[random.Next(species.Length)];
            forest.Plant(random.Next(1000), random.Next(1000), name, name == "Pine" ? "dark green" : "green", $"{name.ToLowerInvariant()}.png");
        }

        output.WriteLine($"Planted {forest.TreeCount} trees using only {factory.CachedCount} shared TreeType objects.");
        output.WriteLine($"First tree: {forest.Trees[0].Draw()}");
        return Task.CompletedTask;
    }
}
