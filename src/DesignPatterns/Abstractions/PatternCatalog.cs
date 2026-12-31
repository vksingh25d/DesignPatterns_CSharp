namespace DesignPatterns.Abstractions;

/// <summary>
/// Discovers every <see cref="IPatternDemo"/> in this assembly.
/// </summary>
public static class PatternCatalog
{
    private static readonly Lazy<IReadOnlyList<IPatternDemo>> Demos = new(Discover);

    public static IReadOnlyList<IPatternDemo> All => Demos.Value;

    public static IPatternDemo? Find(string name)
    {
        var key = Normalize(name);
        return All.FirstOrDefault(d => Normalize(d.Name) == key);
    }

    private static IReadOnlyList<IPatternDemo> Discover() =>
        typeof(PatternCatalog).Assembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IPatternDemo).IsAssignableFrom(t))
            .Select(t => (IPatternDemo)Activator.CreateInstance(t)!)
            .OrderBy(d => d.Category)
            .ThenBy(d => d.Name, StringComparer.Ordinal)
            .ToList();

    private static string Normalize(string value) =>
        new string(value.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
}
