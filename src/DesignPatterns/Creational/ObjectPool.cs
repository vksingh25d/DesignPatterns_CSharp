using System.Collections.Concurrent;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Creational;

/// <summary>
/// Reuses expensive objects instead of creating and destroying them on every request.
/// </summary>
public sealed class ObjectPool<T>
    where T : class
{
    private readonly ConcurrentBag<T> _available = new();
    private readonly Func<T> _factory;
    private readonly Action<T>? _reset;
    private readonly int _maxRetained;
    private int _created;

    public ObjectPool(Func<T> factory, int maxRetained, Action<T>? reset = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxRetained, 1);
        _factory = factory;
        _maxRetained = maxRetained;
        _reset = reset;
    }

    public int CreatedCount => Volatile.Read(ref _created);

    public int AvailableCount => _available.Count;

    public T Rent()
    {
        if (_available.TryTake(out var item))
        {
            return item;
        }

        Interlocked.Increment(ref _created);
        return _factory();
    }

    public void Return(T item)
    {
        _reset?.Invoke(item);
        if (_available.Count < _maxRetained)
        {
            _available.Add(item);
        }
    }
}

public sealed class PooledBuffer
{
    public byte[] Data { get; } = new byte[4096];

    public int Length { get; set; }
}

public sealed class ObjectPoolDemo : IPatternDemo
{
    public string Name => "Object Pool";

    public PatternCategory Category => PatternCategory.Creational;

    public bool IsGangOfFour => false;

    public string Intent => "Reuse a set of initialised objects instead of allocating and destroying them on demand.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var pool = new ObjectPool<PooledBuffer>(() => new PooledBuffer(), maxRetained: 2, reset: b => b.Length = 0);

        for (var request = 1; request <= 5; request++)
        {
            var buffer = pool.Rent();
            buffer.Length = request * 100;
            pool.Return(buffer);
        }

        output.WriteLine($"5 sequential requests created {pool.CreatedCount} buffer(s); {pool.AvailableCount} waiting in the pool.");

        var a = pool.Rent();
        var b = pool.Rent();
        var c = pool.Rent();
        output.WriteLine($"3 concurrent rentals: pool had to create {pool.CreatedCount} buffer(s) in total.");
        pool.Return(a);
        pool.Return(b);
        pool.Return(c);
        output.WriteLine($"After returning all three, the pool keeps at most 2: available={pool.AvailableCount}.");

        return Task.CompletedTask;
    }
}
