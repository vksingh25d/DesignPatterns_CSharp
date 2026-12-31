using DesignPatterns.Abstractions;

namespace DesignPatterns.Resilience;

public sealed class BulkheadRejectedException(string name) : Exception($"Bulkhead '{name}' is full.");

/// <summary>
/// Limits concurrent calls to one dependency (plus a small queue) so that it cannot exhaust
/// resources shared with the rest of the application.
/// </summary>
public sealed class Bulkhead(string name, int maxConcurrency, int maxQueue)
{
    private readonly SemaphoreSlim _slots = new(maxConcurrency, maxConcurrency);
    private int _inUseOrQueued;

    public string Name { get; } = name;

    public int Rejected { get; private set; }

    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Increment(ref _inUseOrQueued) > maxConcurrency + maxQueue)
        {
            Interlocked.Decrement(ref _inUseOrQueued);
            Rejected++;
            throw new BulkheadRejectedException(Name);
        }

        try
        {
            await _slots.WaitAsync(cancellationToken);
            try
            {
                return await action(cancellationToken);
            }
            finally
            {
                _slots.Release();
            }
        }
        finally
        {
            Interlocked.Decrement(ref _inUseOrQueued);
        }
    }
}

public sealed class BulkheadDemo : IPatternDemo
{
    public string Name => "Bulkhead";

    public PatternCategory Category => PatternCategory.Resilience;

    public bool IsGangOfFour => false;

    public string Intent => "Isolate resources per dependency so a failure or overload in one cannot sink the whole system.";

    public async Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var reports = new Bulkhead("reports", maxConcurrency: 2, maxQueue: 1);
        var payments = new Bulkhead("payments", maxConcurrency: 2, maxQueue: 1);

        async Task<string> SlowReport(CancellationToken ct)
        {
            await Task.Delay(100, ct);
            return "report";
        }

        var reportCalls = Enumerable.Range(0, 10).Select(async _ =>
        {
            try
            {
                return await reports.ExecuteAsync(SlowReport, cancellationToken);
            }
            catch (BulkheadRejectedException)
            {
                return "rejected";
            }
        }).ToList();

        var payment = await payments.ExecuteAsync(_ => Task.FromResult("payment ok"), cancellationToken);
        var results = await Task.WhenAll(reportCalls);

        output.WriteLine($"10 report requests during a spike: {results.Count(r => r == "report")} served, {results.Count(r => r == "rejected")} rejected fast");
        output.WriteLine($"Payment call during the spike: {payment} (its bulkhead was unaffected)");
    }
}
