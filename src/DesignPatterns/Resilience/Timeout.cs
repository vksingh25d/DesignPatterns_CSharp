using DesignPatterns.Abstractions;

namespace DesignPatterns.Resilience;

public sealed class TimeoutRejectedException(TimeSpan timeout)
    : Exception($"Operation did not complete within {timeout.TotalMilliseconds:0} ms.");

/// <summary>
/// Bounds how long a caller waits. The token is cancelled so cooperative work stops, and
/// <c>WaitAsync</c> returns control even if the work ignores the token.
/// </summary>
public sealed class TimeoutPolicy(TimeSpan timeout)
{
    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout);
        try
        {
            return await action(timeoutCts.Token).WaitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutRejectedException(timeout);
        }
    }
}

public sealed class TimeoutDemo : IPatternDemo
{
    public string Name => "Timeout";

    public PatternCategory Category => PatternCategory.Resilience;

    public bool IsGangOfFour => false;

    public string Intent => "Bound how long a caller waits for a response so slow dependencies cannot tie up resources indefinitely.";

    public async Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var policy = new TimeoutPolicy(TimeSpan.FromMilliseconds(100));

        var fast = await policy.ExecuteAsync(async ct =>
        {
            await Task.Delay(10, ct);
            return "fast response";
        }, cancellationToken);
        output.WriteLine($"Fast call: {fast}");

        try
        {
            await policy.ExecuteAsync(async ct =>
            {
                await Task.Delay(5_000, ct);
                return "never";
            }, cancellationToken);
        }
        catch (TimeoutRejectedException ex)
        {
            output.WriteLine($"Slow call: {ex.Message}");
        }
    }
}
