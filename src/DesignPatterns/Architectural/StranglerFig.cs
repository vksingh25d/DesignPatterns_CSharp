using DesignPatterns.Abstractions;

namespace DesignPatterns.Architectural.StranglerFig;

public interface IRequestHandler
{
    string Handle(string route);
}

public sealed class LegacyMonolith : IRequestHandler
{
    public string Handle(string route) => $"monolith handled {route}";
}

public sealed class ModernOrdersService : IRequestHandler
{
    public string Handle(string route) => $"orders microservice handled {route}";
}

public sealed class ModernCatalogService : IRequestHandler
{
    public string Handle(string route) => $"catalog microservice handled {route}";
}

/// <summary>
/// Routing facade placed in front of the legacy system. Routes move to new services one at a time
/// until the monolith receives no traffic and can be removed.
/// </summary>
public sealed class StranglerFacade(IRequestHandler legacy)
{
    private readonly Dictionary<string, IRequestHandler> _migrated = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<string> MigratedPrefixes => _migrated.Keys;

    public void Migrate(string routePrefix, IRequestHandler modern) => _migrated[routePrefix] = modern;

    public void Rollback(string routePrefix) => _migrated.Remove(routePrefix);

    public string Handle(string route)
    {
        var match = _migrated
            .Where(m => route.StartsWith(m.Key, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(m => m.Key.Length)
            .Select(m => m.Value)
            .FirstOrDefault();

        return (match ?? legacy).Handle(route);
    }
}

public sealed class StranglerFigDemo : IPatternDemo
{
    public string Name => "Strangler Fig";

    public PatternCategory Category => PatternCategory.Architectural;

    public bool IsGangOfFour => false;

    public string Intent => "Incrementally migrate a legacy system by routing features to new services until the old system can be retired.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var facade = new StranglerFacade(new LegacyMonolith());
        string[] routes = ["/orders/1", "/catalog/books", "/invoices/9"];

        void PrintPhase(string phase)
        {
            output.WriteLine(phase);
            foreach (var route in routes)
            {
                output.WriteLine($"  {facade.Handle(route)}");
            }
        }

        PrintPhase("Phase 0: everything on the monolith");
        facade.Migrate("/orders", new ModernOrdersService());
        PrintPhase("Phase 1: /orders migrated");
        facade.Migrate("/catalog", new ModernCatalogService());
        PrintPhase("Phase 2: /catalog migrated");
        return Task.CompletedTask;
    }
}
