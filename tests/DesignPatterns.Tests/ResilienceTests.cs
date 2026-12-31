using DesignPatterns.Resilience;

namespace DesignPatterns.Tests;

public class ResilienceTests
{
    private static Task<int> Fail(CancellationToken _) => throw new HttpRequestException("boom");

    [Fact]
    public async Task Circuit_breaker_opens_after_threshold_then_half_opens_and_closes()
    {
        var clock = new ManualTimeProvider();
        var breaker = new CircuitBreaker(failureThreshold: 2, openDuration: TimeSpan.FromSeconds(30), clock);

        await Assert.ThrowsAsync<HttpRequestException>(() => breaker.ExecuteAsync(Fail));
        Assert.Equal(CircuitState.Closed, breaker.State);
        await Assert.ThrowsAsync<HttpRequestException>(() => breaker.ExecuteAsync(Fail));
        Assert.Equal(CircuitState.Open, breaker.State);

        var calls = 0;
        await Assert.ThrowsAsync<BrokenCircuitException>(() => breaker.ExecuteAsync(_ => Task.FromResult(++calls)));
        Assert.Equal(0, calls);

        clock.Advance(TimeSpan.FromSeconds(31));
        Assert.Equal(CircuitState.HalfOpen, breaker.State);
        Assert.Equal(1, await breaker.ExecuteAsync(_ => Task.FromResult(++calls)));
        Assert.Equal(CircuitState.Closed, breaker.State);
    }

    [Fact]
    public async Task Circuit_breaker_reopens_when_half_open_trial_fails()
    {
        var clock = new ManualTimeProvider();
        var breaker = new CircuitBreaker(1, TimeSpan.FromSeconds(10), clock);
        await Assert.ThrowsAsync<HttpRequestException>(() => breaker.ExecuteAsync(Fail));

        clock.Advance(TimeSpan.FromSeconds(11));
        await Assert.ThrowsAsync<HttpRequestException>(() => breaker.ExecuteAsync(Fail));

        Assert.Equal(CircuitState.Open, breaker.State);
    }

    [Fact]
    public async Task Retry_retries_transient_errors_with_exponential_backoff()
    {
        var delays = new List<TimeSpan>();
        var policy = new RetryPolicy(4, TimeSpan.FromMilliseconds(100), delay: (d, _) => { delays.Add(d); return Task.CompletedTask; });
        var calls = 0;

        var result = await policy.ExecuteAsync(_ => ++calls < 4 ? throw new TimeoutException() : Task.FromResult("ok"));

        Assert.Equal("ok", result);
        Assert.Equal([100, 200, 400], delays.Select(d => d.TotalMilliseconds));
    }

    [Fact]
    public async Task Retry_gives_up_after_max_attempts_and_skips_non_transient_errors()
    {
        var policy = new RetryPolicy(3, TimeSpan.Zero);
        var calls = 0;

        await Assert.ThrowsAsync<TimeoutException>(() => policy.ExecuteAsync<int>(_ => { calls++; throw new TimeoutException(); }));
        Assert.Equal(3, calls);

        calls = 0;
        await Assert.ThrowsAsync<ArgumentException>(() => policy.ExecuteAsync<int>(_ => { calls++; throw new ArgumentException(); }));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Bulkhead_rejects_calls_beyond_concurrency_plus_queue()
    {
        var bulkhead = new Bulkhead("db", maxConcurrency: 1, maxQueue: 1);
        var gate = new TaskCompletionSource<int>();

        var running = bulkhead.ExecuteAsync(_ => gate.Task);
        var queued = bulkhead.ExecuteAsync(_ => Task.FromResult(2));
        await Assert.ThrowsAsync<BulkheadRejectedException>(() => bulkhead.ExecuteAsync(_ => Task.FromResult(3)));

        gate.SetResult(1);
        Assert.Equal([1, 2], await Task.WhenAll(running, queued));
        Assert.Equal(1, bulkhead.Rejected);
    }

    [Fact]
    public async Task Timeout_throws_when_operation_is_too_slow()
    {
        var policy = new TimeoutPolicy(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAsync<TimeoutRejectedException>(() => policy.ExecuteAsync(async ct =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return 0;
        }));
        Assert.Equal(7, await policy.ExecuteAsync(_ => Task.FromResult(7)));
    }

    [Fact]
    public void Rate_limiter_throttles_bursts_and_refills_over_time()
    {
        var clock = new ManualTimeProvider();
        var limiter = new TokenBucketRateLimiter(capacity: 3, tokensPerSecond: 1, clock);

        Assert.Equal([true, true, true, false], Enumerable.Range(0, 4).Select(_ => limiter.TryAcquire()));

        clock.Advance(TimeSpan.FromSeconds(2));
        Assert.True(limiter.TryAcquire());
        Assert.True(limiter.TryAcquire());
        Assert.False(limiter.TryAcquire());
    }

    [Fact]
    public async Task Fallback_returns_substitute_only_for_handled_errors()
    {
        var policy = new FallbackPolicy<string>((_, _) => Task.FromResult("cached"), ex => ex is HttpRequestException);

        Assert.Equal("live", await policy.ExecuteAsync(_ => Task.FromResult("live")));
        Assert.Equal("cached", await policy.ExecuteAsync(_ => throw new HttpRequestException()));
        await Assert.ThrowsAsync<InvalidOperationException>(() => policy.ExecuteAsync(_ => throw new InvalidOperationException()));
        Assert.Equal(1, policy.FallbacksUsed);
    }
}
