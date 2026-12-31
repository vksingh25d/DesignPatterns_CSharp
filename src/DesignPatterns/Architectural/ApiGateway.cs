using DesignPatterns.Abstractions;

namespace DesignPatterns.Architectural.ApiGateway;

public sealed record GatewayResponse(int StatusCode, string Body);

public interface IBackendService
{
    Task<string> GetAsync(string path, CancellationToken cancellationToken);
}

public sealed class UserService : IBackendService
{
    public Task<string> GetAsync(string path, CancellationToken cancellationToken) =>
        Task.FromResult($"{{\"user\":\"{path.Split('/').Last()}\",\"name\":\"Alice\"}}");
}

public sealed class OrderService : IBackendService
{
    public async Task<string> GetAsync(string path, CancellationToken cancellationToken)
    {
        await Task.Delay(20, cancellationToken);
        return "{\"orders\":[101,102]}";
    }
}

public sealed class RecommendationService : IBackendService
{
    public async Task<string> GetAsync(string path, CancellationToken cancellationToken)
    {
        await Task.Delay(20, cancellationToken);
        return "{\"recommended\":[\"book-7\",\"pen-3\"]}";
    }
}

/// <summary>
/// Single entry point for clients: authenticates, routes by path prefix, and aggregates calls to
/// several back ends into one response.
/// </summary>
public sealed class ApiGateway(IReadOnlySet<string> validApiKeys)
{
    private readonly Dictionary<string, IBackendService> _routes = new(StringComparer.OrdinalIgnoreCase);

    public ApiGateway Route(string prefix, IBackendService service)
    {
        _routes[prefix] = service;
        return this;
    }

    public async Task<GatewayResponse> HandleAsync(string path, string? apiKey, CancellationToken cancellationToken = default)
    {
        if (apiKey is null || !validApiKeys.Contains(apiKey))
        {
            return new GatewayResponse(401, "{\"error\":\"invalid api key\"}");
        }

        if (path.StartsWith("/dashboard/", StringComparison.OrdinalIgnoreCase))
        {
            return await AggregateDashboardAsync(path["/dashboard/".Length..], cancellationToken);
        }

        var service = _routes.Where(r => path.StartsWith(r.Key, StringComparison.OrdinalIgnoreCase)).Select(r => r.Value).FirstOrDefault();
        return service is null
            ? new GatewayResponse(404, "{\"error\":\"no route\"}")
            : new GatewayResponse(200, await service.GetAsync(path, cancellationToken));
    }

    private async Task<GatewayResponse> AggregateDashboardAsync(string userId, CancellationToken cancellationToken)
    {
        var user = _routes["/users"].GetAsync($"/users/{userId}", cancellationToken);
        var orders = _routes["/orders"].GetAsync($"/orders?user={userId}", cancellationToken);
        var recommendations = _routes["/recommendations"].GetAsync($"/recommendations/{userId}", cancellationToken);
        await Task.WhenAll(user, orders, recommendations);
        return new GatewayResponse(200, $"{{\"profile\":{user.Result},\"orders\":{orders.Result},\"recommendations\":{recommendations.Result}}}");
    }
}

public sealed class ApiGatewayDemo : IPatternDemo
{
    public string Name => "API Gateway";

    public PatternCategory Category => PatternCategory.Architectural;

    public bool IsGangOfFour => false;

    public string Intent => "Provide a single entry point that routes, secures and aggregates requests to multiple back-end services.";

    public async Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var gateway = new ApiGateway(new HashSet<string> { "key-123" })
            .Route("/users", new UserService())
            .Route("/orders", new OrderService())
            .Route("/recommendations", new RecommendationService());

        output.WriteLine($"GET /users/7 (no key):  {await gateway.HandleAsync("/users/7", null, cancellationToken)}");
        output.WriteLine($"GET /users/7:           {await gateway.HandleAsync("/users/7", "key-123", cancellationToken)}");
        output.WriteLine($"GET /dashboard/7:       {await gateway.HandleAsync("/dashboard/7", "key-123", cancellationToken)}");
        output.WriteLine($"GET /unknown:           {await gateway.HandleAsync("/unknown", "key-123", cancellationToken)}");
    }
}
