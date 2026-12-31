using DesignPatterns.Abstractions;

namespace DesignPatterns.Structural;

public interface IDocument
{
    string Title { get; }

    string GetContent(string userRole);
}

/// <summary>Real subject: expensive to create because it loads content eagerly.</summary>
public sealed class StoredDocument : IDocument
{
    private readonly string _content;

    public StoredDocument(string title)
    {
        Title = title;
        LoadCount++;
        _content = $"<contents of {title}>";
    }

    public static int LoadCount { get; private set; }

    public string Title { get; }

    public string GetContent(string userRole) => _content;

    internal static void ResetLoadCount() => LoadCount = 0;
}

/// <summary>
/// Proxy with the same interface as the real subject. It defers creation until first use
/// (virtual proxy) and checks permissions before forwarding (protection proxy).
/// </summary>
public sealed class SecureLazyDocumentProxy(string title, IReadOnlySet<string> allowedRoles) : IDocument
{
    private StoredDocument? _real;

    public string Title { get; } = title;

    public bool IsLoaded => _real is not null;

    public string GetContent(string userRole)
    {
        if (!allowedRoles.Contains(userRole))
        {
            throw new UnauthorizedAccessException($"Role '{userRole}' may not read '{Title}'.");
        }

        _real ??= new StoredDocument(Title);
        return _real.GetContent(userRole);
    }
}

public sealed class ProxyDemo : IPatternDemo
{
    public string Name => "Proxy";

    public PatternCategory Category => PatternCategory.Structural;

    public bool IsGangOfFour => true;

    public string Intent => "Provide a surrogate or placeholder for another object to control access to it.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var docs = Enumerable.Range(1, 100)
            .Select(i => new SecureLazyDocumentProxy($"Report-{i}", new HashSet<string> { "admin", "auditor" }))
            .ToList();

        output.WriteLine($"Listed {docs.Count} documents; loaded so far: {docs.Count(d => d.IsLoaded)}");

        try
        {
            docs[0].GetContent("guest");
        }
        catch (UnauthorizedAccessException ex)
        {
            output.WriteLine($"Protection proxy: {ex.Message}");
        }

        output.WriteLine($"Admin reads Report-1: {docs[0].GetContent("admin")}");
        output.WriteLine($"Loaded so far: {docs.Count(d => d.IsLoaded)}");
        return Task.CompletedTask;
    }
}
