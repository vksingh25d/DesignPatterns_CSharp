using DesignPatterns.Abstractions;

namespace DesignPatterns.Resilience;

public enum CircuitState
{
    Closed,
    Open,
    HalfOpen,
}

public sealed class BrokenCircuitException(TimeSpan retryAfter)
    : Exception($"Circuit is open; retry after {retryAfter.TotalMilliseconds:0} ms.")
{
    public TimeSpan RetryAfter { get; } = retryAfter;
}

/// <summary>
/// Closed: calls flow and failures are counted. Open: calls fail fast. HalfOpen: one trial call
/// decides whether to close again or re-open.
/// </summary>
public sealed class CircuitBreaker(int failureThreshold, TimeSpan openDuration, TimeProvider? timeProvider = null)
{
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;
    private readonly object _gate = new();
    private CircuitState _state = CircuitState.Closed;
    private int _consecutiveFailures;
    private DateTimeOffset _openedAt;
    private bool _trialInFlight;

    public CircuitState State
    {
        get
        {
            lock (_gate)
            {
                return CurrentState();
            }
        }
    }

    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var state = CurrentState();
            if (state == CircuitState.Open || (state == CircuitState.HalfOpen && _trialInFlight))
            {
                throw new BrokenCircuitException(RetryAfter());
            }

            if (state == CircuitState.HalfOpen)
            {
                _trialInFlight = true;
            }
        }

        try
        {
            var result = await action(cancellationToken);
            lock (_gate)
            {
                _state = CircuitState.Closed;
                _consecutiveFailures = 0;
                _trialInFlight = false;
            }

            return result;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            lock (_gate)
            {
                _trialInFlight = false;
                _consecutiveFailures++;
                if (CurrentState() == CircuitState.HalfOpen || _consecutiveFailures >= failureThreshold)
                {
                    _state = CircuitState.Open;
                    _openedAt = _time.GetUtcNow();
                }
            }

            throw;
        }
    }

    private CircuitState CurrentState()
    {
        if (_state == CircuitState.Open && _time.GetUtcNow() - _openedAt >= openDuration)
        {
            _state = CircuitState.HalfOpen;
        }

        return _state;
    }

    private TimeSpan RetryAfter()
    {
        var remaining = openDuration - (_time.GetUtcNow() - _openedAt);
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }
}

public sealed class CircuitBreakerDemo : IPatternDemo
{
    public string Name => "Circuit Breaker";

    public PatternCategory Category => PatternCategory.Resilience;

    public bool IsGangOfFour => false;

    public string Intent => "Stop calling a failing dependency for a while so it can recover, failing fast instead.";

    public async Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var breaker = new CircuitBreaker(failureThreshold: 3, openDuration: TimeSpan.FromMilliseconds(200));
        var healthy = false;

        Task<string> CallInventory(CancellationToken _) =>
            healthy ? Task.FromResult("200 OK") : throw new HttpRequestException("503 Service Unavailable");

        async Task Attempt(int n)
        {
            try
            {
                output.WriteLine($"Call {n}: {await breaker.ExecuteAsync(CallInventory, cancellationToken)} (state {breaker.State})");
            }
            catch (Exception ex) when (ex is HttpRequestException or BrokenCircuitException)
            {
                output.WriteLine($"Call {n}: {ex.GetType().Name}: {ex.Message} (state {breaker.State})");
            }
        }

        for (var i = 1; i <= 5; i++)
        {
            await Attempt(i);
        }

        output.WriteLine("... dependency recovers, waiting for the open period to elapse ...");
        healthy = true;
        await Task.Delay(250, cancellationToken);
        output.WriteLine($"State before next call: {breaker.State}");
        await Attempt(6);
    }
}
