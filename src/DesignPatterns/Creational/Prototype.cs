using DesignPatterns.Abstractions;

namespace DesignPatterns.Creational;

public interface IPrototype<out T>
{
    T Clone();
}

public sealed class Author(string name)
{
    public string Name { get; set; } = name;
}

public sealed class DocumentTemplate : IPrototype<DocumentTemplate>
{
    public required string Title { get; set; }

    public required Author Author { get; set; }

    public List<string> Sections { get; init; } = [];

    /// <summary>Shallow copy: reference-type members are shared with the original.</summary>
    public DocumentTemplate ShallowClone() => (DocumentTemplate)MemberwiseClone();

    /// <summary>Deep copy: the clone owns its own author and section list.</summary>
    public DocumentTemplate Clone() => new()
    {
        Title = Title,
        Author = new Author(Author.Name),
        Sections = [.. Sections],
    };
}

/// <summary>Keeps pre-configured prototypes and hands out copies of them.</summary>
public sealed class PrototypeRegistry<T>
    where T : IPrototype<T>
{
    private readonly Dictionary<string, T> _prototypes = new(StringComparer.OrdinalIgnoreCase);

    public void Register(string key, T prototype) => _prototypes[key] = prototype;

    public T Create(string key) =>
        _prototypes.TryGetValue(key, out var prototype)
            ? prototype.Clone()
            : throw new KeyNotFoundException($"No prototype registered for '{key}'.");
}

public sealed class PrototypeDemo : IPatternDemo
{
    public string Name => "Prototype";

    public PatternCategory Category => PatternCategory.Creational;

    public bool IsGangOfFour => true;

    public string Intent => "Create new objects by copying a prototypical instance.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var registry = new PrototypeRegistry<DocumentTemplate>();
        registry.Register("design-doc", new DocumentTemplate
        {
            Title = "Design Document",
            Author = new Author("Architecture Team"),
            Sections = ["Context", "Decision", "Consequences"],
        });

        var doc = registry.Create("design-doc");
        doc.Title = "Payments ADR";
        doc.Sections.Add("Alternatives");
        output.WriteLine($"Deep clone: '{doc.Title}' with {doc.Sections.Count} sections; prototype still has {registry.Create("design-doc").Sections.Count}.");

        var original = registry.Create("design-doc");
        var shallow = original.ShallowClone();
        shallow.Author.Name = "Someone Else";
        output.WriteLine($"Shallow clone shares references: original author is now '{original.Author.Name}'.");

        return Task.CompletedTask;
    }
}
