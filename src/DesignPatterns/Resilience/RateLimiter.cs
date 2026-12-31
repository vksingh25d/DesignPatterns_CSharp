using DesignPatterns.Abstractions;

namespace DesignPatterns.Resilience;

/// <summary>
/// Token bucket: holds up to <c>capacity</c> tokens, refilled continuously at <c>tokensPerSecond</c>.
/// Each request spends a token; when the bucket is empty, requests are throttled.
/// </summary>
public sealed class TokenBucketRateLimiter
{
    private readonly int _capacity;
    private readonly double _tokensPerSecond;
    private readonly TimeProvider _time;
    private readonly object _gate = new();
    private double _tokens;
    private DateTimeOffset _lastRefill;

    public TokenBucketRateLimiter(int capacity, double tokensPerSecond, TimeProvider? timeProvider = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        _capacity = capacity;
        _tokensPerSecond = tokensPerSecond;
        _time = timeProvider ?? TimeProvider.System;
        _tokens = capacity;
        _lastRefill = _time.GetUtcNow();
    }

    public double AvailableTokens
    {
        get
        {
            lock (_gate)
            {
                Refill();
                return _tokens;
            }
        }
    }

    public bool TryAcquire(int permits = 1)
    {
        lock (_gate)
        {
            Refill();
            if (_tokens < permits)
            {
                return false;
            }

            _tokens -= permits;
            return true;
        }
    }

    private void Refill()
    {
        var now = _time.GetUtcNow();
        _tokens = Math.Min(_capacity, _tokens + ((now - _lastRefill).TotalSeconds * _tokensPerSecond));
        _lastRefill = now;
    }
}

public sealed class RateLimiterDemo : IPatternDemo
{
    public string Name => "Rate Limiter";

    public PatternCategory Category => PatternCategory.Resilience;

    public bool IsGangOfFour => false;

    public string Intent => "Control the rate of requests a client may make so that a service is not overwhelmed (throttling).";

    public async Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var limiter = new TokenBucketRateLimiter(capacity: 5, tokensPerSecond: 20);

        var burst = Enumerable.Range(0, 10).Select(_ => limiter.TryAcquire()).ToList();
        output.WriteLine($"Burst of 10 requests: {burst.Count(ok => ok)} allowed, {burst.Count(ok => !ok)} throttled (HTTP 429)");

        await Task.Delay(150, cancellationToken);
        output.WriteLine($"After 150 ms the bucket refilled to ~{Math.Floor(limiter.AvailableTokens)} tokens; next request allowed: {limiter.TryAcquire()}");
    }
}
