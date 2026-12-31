using DesignPatterns.Abstractions;

namespace DesignPatterns.Resilience;

/// <summary>
/// Retries transient failures with exponential backoff and optional jitter.
/// </summary>
public sealed class RetryPolicy
{
    private readonly int _maxAttempts;
    private readonly TimeSpan _baseDelay;
    private readonly Func<Exception, bool> _isTransient;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;
    private readonly Random? _jitter;

    public RetryPolicy(
        int maxAttempts,
        TimeSpan baseDelay,
        Func<Exception, bool>? isTransient = null,
        bool useJitter = false,
        Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);
        _maxAttempts = maxAttempts;
        _baseDelay = baseDelay;
        _isTransient = isTransient ?? (ex => ex is TimeoutException or HttpRequestException);
        _jitter = useJitter ? Random.Shared : null;
        _delay = delay ?? ((d, ct) => Task.Delay(d, ct));
    }

    public event Action<int, Exception, TimeSpan>? Retrying;

    public TimeSpan DelayFor(int attempt)
    {
        var exponential = TimeSpan.FromTicks(_baseDelay.Ticks * (1L << (attempt - 1)));
        return _jitter is null ? exponential : exponential + TimeSpan.FromMilliseconds(_jitter.Next(0, (int)_baseDelay.TotalMilliseconds + 1));
    }

    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await action(cancellationToken);
            }
            catch (Exception ex) when (attempt < _maxAttempts && _isTransient(ex) && !cancellationToken.IsCancellationRequested)
            {
                var wait = DelayFor(attempt);
                Retrying?.Invoke(attempt, ex, wait);
                await _delay(wait, cancellationToken);
            }
        }
    }
}

public sealed class RetryDemo : IPatternDemo
{
    public string Name => "Retry";

    public PatternCategory Category => PatternCategory.Resilience;

    public bool IsGangOfFour => false;

    public string Intent => "Transparently retry an operation that failed for a transient reason, backing off between attempts.";

    public async Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var policy = new RetryPolicy(maxAttempts: 4, baseDelay: TimeSpan.FromMilliseconds(10));
        policy.Retrying += (attempt, ex, wait) => output.WriteLine($"Attempt {attempt} failed ({ex.Message}); retrying in {wait.TotalMilliseconds} ms");

        var calls = 0;
        var result = await policy.ExecuteAsync(
            _ => ++calls < 3 ? throw new TimeoutException("timed out") : Task.FromResult("exchange rate 1.08"),
            cancellationToken);
        output.WriteLine($"Succeeded after {calls} attempts: {result}");

        try
        {
            await policy.ExecuteAsync<string>(_ => throw new ArgumentException("bad currency code"), cancellationToken);
        }
        catch (ArgumentException ex)
        {
            output.WriteLine($"Non-transient error is not retried: {ex.Message}");
        }
    }
}
