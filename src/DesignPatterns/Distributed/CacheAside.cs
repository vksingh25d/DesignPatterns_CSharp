using System.Collections.Concurrent;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Distributed.CacheAside;

public sealed record ProductDetails(string Sku, string Name, decimal Price);

/// <summary>Simple TTL cache; stands in for Redis or IMemoryCache.</summary>
public sealed class TtlCache<TKey, TValue>(TimeSpan ttl, TimeProvider? timeProvider = null)
    where TKey : notnull
{
    private readonly ConcurrentDictionary<TKey, (TValue Value, DateTimeOffset ExpiresAt)> _entries = new();
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    public bool TryGet(TKey key, out TValue? value)
    {
        if (_entries.TryGetValue(key, out var entry) && entry.ExpiresAt > _time.GetUtcNow())
        {
            value = entry.Value;
            return true;
        }

        _entries.TryRemove(key, out _);
        value = default;
        return false;
    }

    public void Set(TKey key, TValue value) => _entries[key] = (value, _time.GetUtcNow() + ttl);

    public void Remove(TKey key) => _entries.TryRemove(key, out _);
}

/// <summary>The slow system of record.</summary>
public sealed class ProductDatabase
{
    private readonly Dictionary<string, ProductDetails> _rows = new()
    {
        ["SKU-1"] = new("SKU-1", "Desk lamp", 39m),
        ["SKU-2"] = new("SKU-2", "Office chair", 189m),
    };

    public int Reads { get; private set; }

    public ProductDetails? Read(string sku)
    {
        Reads++;
        return _rows.GetValueOrDefault(sku);
    }

    public void Write(ProductDetails product) => _rows[product.Sku] = product;
}

/// <summary>
/// The application, not the cache, is responsible for loading data into the cache on a miss and
/// invalidating it on writes.
/// </summary>
public sealed class ProductCatalog(ProductDatabase database, TtlCache<string, ProductDetails> cache)
{
    public ProductDetails? Get(string sku)
    {
        if (cache.TryGet(sku, out var cached))
        {
            return cached;
        }

        var product = database.Read(sku);
        if (product is not null)
        {
            cache.Set(sku, product);
        }

        return product;
    }

    public void UpdatePrice(string sku, decimal price)
    {
        var product = database.Read(sku) ?? throw new KeyNotFoundException(sku);
        database.Write(product with { Price = price });
        cache.Remove(sku);
    }
}

public sealed class CacheAsideDemo : IPatternDemo
{
    public string Name => "Cache-Aside";

    public PatternCategory Category => PatternCategory.Distributed;

    public bool IsGangOfFour => false;

    public string Intent => "Load data into a cache on demand from the data store, and invalidate it when the data changes.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var database = new ProductDatabase();
        var catalog = new ProductCatalog(database, new TtlCache<string, ProductDetails>(TimeSpan.FromMinutes(5)));

        for (var i = 0; i < 5; i++)
        {
            catalog.Get("SKU-1");
        }

        output.WriteLine($"5 reads of SKU-1 -> database reads: {database.Reads} (1 miss, 4 cache hits)");

        catalog.UpdatePrice("SKU-1", 29m);
        output.WriteLine($"After price update (cache invalidated): {catalog.Get("SKU-1")}; database reads: {database.Reads}");
        return Task.CompletedTask;
    }
}
