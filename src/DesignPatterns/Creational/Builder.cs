using DesignPatterns.Abstractions;

namespace DesignPatterns.Creational;

/// <summary>Immutable product. It can only be created through <see cref="HttpRequestBuilder"/>.</summary>
public sealed class HttpRequestSpec
{
    internal HttpRequestSpec(string method, Uri uri, IReadOnlyDictionary<string, string> headers, string? body, TimeSpan timeout)
    {
        Method = method;
        Uri = uri;
        Headers = headers;
        Body = body;
        Timeout = timeout;
    }

    public string Method { get; }

    public Uri Uri { get; }

    public IReadOnlyDictionary<string, string> Headers { get; }

    public string? Body { get; }

    public TimeSpan Timeout { get; }

    public override string ToString() =>
        $"{Method} {Uri} headers=[{string.Join(", ", Headers.Select(h => $"{h.Key}: {h.Value}"))}] timeout={Timeout.TotalSeconds}s body={Body ?? "<none>"}";
}

/// <summary>Fluent builder that assembles the product step by step and validates it once at the end.</summary>
public sealed class HttpRequestBuilder
{
    private readonly Dictionary<string, string> _headers = new(StringComparer.OrdinalIgnoreCase);
    private string _method = "GET";
    private Uri? _uri;
    private string? _body;
    private TimeSpan _timeout = TimeSpan.FromSeconds(30);

    public HttpRequestBuilder WithMethod(string method)
    {
        _method = method.ToUpperInvariant();
        return this;
    }

    public HttpRequestBuilder WithUrl(string url)
    {
        _uri = new Uri(url, UriKind.Absolute);
        return this;
    }

    public HttpRequestBuilder WithHeader(string name, string value)
    {
        _headers[name] = value;
        return this;
    }

    public HttpRequestBuilder WithJsonBody(string json)
    {
        _body = json;
        return WithHeader("Content-Type", "application/json");
    }

    public HttpRequestBuilder WithTimeout(TimeSpan timeout)
    {
        _timeout = timeout;
        return this;
    }

    public HttpRequestSpec Build()
    {
        if (_uri is null)
        {
            throw new InvalidOperationException("A URL is required.");
        }

        if (_body is not null && _method is "GET" or "HEAD")
        {
            throw new InvalidOperationException($"{_method} requests cannot have a body.");
        }

        return new HttpRequestSpec(_method, _uri, new Dictionary<string, string>(_headers), _body, _timeout);
    }
}

/// <summary>Director: encodes common construction sequences so callers do not repeat them.</summary>
public static class HttpRequestDirector
{
    public static HttpRequestSpec CreateJsonPost(string url, string json, string bearerToken) =>
        new HttpRequestBuilder()
            .WithMethod("POST")
            .WithUrl(url)
            .WithHeader("Authorization", $"Bearer {bearerToken}")
            .WithJsonBody(json)
            .WithTimeout(TimeSpan.FromSeconds(10))
            .Build();
}

public sealed class BuilderDemo : IPatternDemo
{
    public string Name => "Builder";

    public PatternCategory Category => PatternCategory.Creational;

    public bool IsGangOfFour => true;

    public string Intent => "Separate the construction of a complex object from its representation.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var get = new HttpRequestBuilder().WithUrl("https://api.example.com/orders/42").WithHeader("Accept", "application/json").Build();
        output.WriteLine($"Built step by step: {get}");

        var post = HttpRequestDirector.CreateJsonPost("https://api.example.com/orders", "{\"sku\":\"ABC\"}", "token-123");
        output.WriteLine($"Built by director:  {post}");

        try
        {
            new HttpRequestBuilder().WithUrl("https://api.example.com").WithJsonBody("{}").Build();
        }
        catch (InvalidOperationException ex)
        {
            output.WriteLine($"Validation in Build(): {ex.Message}");
        }

        return Task.CompletedTask;
    }
}
