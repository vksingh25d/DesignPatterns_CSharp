using System.Collections.Concurrent;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Creational;

/// <summary>
/// Thread-safe, lazily created singleton. <see cref="Lazy{T}"/> guarantees exactly one instance
/// even when many threads ask for it at the same time.
/// </summary>
public sealed class AppConfiguration
{
    private static readonly Lazy<AppConfiguration> LazyInstance = new(() => new AppConfiguration());

    private readonly ConcurrentDictionary<string, string> _settings = new(StringComparer.OrdinalIgnoreCase);

    private AppConfiguration()
    {
        InstanceId = Guid.NewGuid();
        _settings["Environment"] = "Development";
    }

    public static AppConfiguration Instance => LazyInstance.Value;

    public Guid InstanceId { get; }

    public string? Get(string key) => _settings.TryGetValue(key, out var value) ? value : null;

    public void Set(string key, string value) => _settings[key] = value;
}

public sealed class SingletonDemo : IPatternDemo
{
    public string Name => "Singleton";

    public PatternCategory Category => PatternCategory.Creational;

    public bool IsGangOfFour => true;

    public string Intent => "Ensure a class has only one instance and provide a global point of access to it.";

    public async Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var ids = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => Task.Run(() => AppConfiguration.Instance.InstanceId, cancellationToken)));

        output.WriteLine($"8 concurrent callers saw {ids.Distinct().Count()} instance(s): {ids[0]}");

        AppConfiguration.Instance.Set("FeatureFlag", "on");
        output.WriteLine($"A setting written through one reference is visible through another: FeatureFlag={AppConfiguration.Instance.Get("FeatureFlag")}");
    }
}
