using DesignPatterns.Abstractions;

namespace DesignPatterns.Resilience;

/// <summary>Returns a substitute value when the primary operation fails with a handled exception.</summary>
public sealed class FallbackPolicy<T>(Func<Exception, CancellationToken, Task<T>> fallback, Func<Exception, bool>? handles = null)
{
    private readonly Func<Exception, bool> _handles = handles ?? (_ => true);

    public int FallbacksUsed { get; private set; }

    public async Task<T> ExecuteAsync(Func<CancellationToken, Task<T>> primary, CancellationToken cancellationToken = default)
    {
        try
        {
            return await primary(cancellationToken);
        }
        catch (Exception ex) when (_handles(ex) && ex is not OperationCanceledException)
        {
            FallbacksUsed++;
            return await fallback(ex, cancellationToken);
        }
    }
}

public sealed class FallbackDemo : IPatternDemo
{
    public string Name => "Fallback";

    public PatternCategory Category => PatternCategory.Resilience;

    public bool IsGangOfFour => false;

    public string Intent => "Provide an alternative result (cached, default or degraded) when an operation fails.";

    public async Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> popular = ["best-seller-1", "best-seller-2"];
        var policy = new FallbackPolicy<IReadOnlyList<string>>(
            (ex, _) => Task.FromResult(popular),
            ex => ex is HttpRequestException or TimeoutException);

        var personalised = await policy.ExecuteAsync(_ => Task.FromResult<IReadOnlyList<string>>(["for-you-1", "for-you-2"]), cancellationToken);
        output.WriteLine($"Healthy service: {string.Join(", ", personalised)}");

        var degraded = await policy.ExecuteAsync(_ => throw new HttpRequestException("recommendation engine down"), cancellationToken);
        output.WriteLine($"Failing service: {string.Join(", ", degraded)} (static fallback, fallbacks used: {policy.FallbacksUsed})");
    }
}
