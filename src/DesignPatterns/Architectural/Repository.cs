using DesignPatterns.Abstractions;

namespace DesignPatterns.Architectural.Repository;

public interface IEntity<out TKey>
{
    TKey Id { get; }
}

/// <summary>Collection-like abstraction over persistence; the domain never sees the storage technology.</summary>
public interface IRepository<TEntity, in TKey>
    where TEntity : IEntity<TKey>
    where TKey : notnull
{
    TEntity? GetById(TKey id);

    IReadOnlyList<TEntity> List(Func<TEntity, bool>? predicate = null);

    void Add(TEntity entity);

    void Update(TEntity entity);

    bool Remove(TKey id);
}

public class InMemoryRepository<TEntity, TKey> : IRepository<TEntity, TKey>
    where TEntity : IEntity<TKey>
    where TKey : notnull
{
    private readonly Dictionary<TKey, TEntity> _items = [];

    public TEntity? GetById(TKey id) => _items.GetValueOrDefault(id);

    public IReadOnlyList<TEntity> List(Func<TEntity, bool>? predicate = null) =>
        (predicate is null ? _items.Values : _items.Values.Where(predicate)).ToList();

    public void Add(TEntity entity)
    {
        if (!_items.TryAdd(entity.Id, entity))
        {
            throw new InvalidOperationException($"Entity {entity.Id} already exists.");
        }
    }

    public void Update(TEntity entity)
    {
        if (!_items.ContainsKey(entity.Id))
        {
            throw new KeyNotFoundException($"Entity {entity.Id} not found.");
        }

        _items[entity.Id] = entity;
    }

    public bool Remove(TKey id) => _items.Remove(id);
}

public sealed record Customer(Guid Id, string Name, string Email, bool IsActive = true) : IEntity<Guid>;

/// <summary>Domain-specific repository adds intention-revealing queries.</summary>
public interface ICustomerRepository : IRepository<Customer, Guid>
{
    Customer? FindByEmail(string email);

    IReadOnlyList<Customer> ActiveCustomers();
}

public sealed class InMemoryCustomerRepository : InMemoryRepository<Customer, Guid>, ICustomerRepository
{
    public Customer? FindByEmail(string email) =>
        List(c => string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase)).FirstOrDefault();

    public IReadOnlyList<Customer> ActiveCustomers() => List(c => c.IsActive);
}

public sealed class RepositoryDemo : IPatternDemo
{
    public string Name => "Repository";

    public PatternCategory Category => PatternCategory.Architectural;

    public bool IsGangOfFour => false;

    public string Intent => "Mediate between the domain and data mapping layers using a collection-like interface for domain objects.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        ICustomerRepository customers = new InMemoryCustomerRepository();
        var alice = new Customer(Guid.NewGuid(), "Alice", "alice@example.com");
        customers.Add(alice);
        customers.Add(new Customer(Guid.NewGuid(), "Bob", "bob@example.com"));
        customers.Update(alice with { IsActive = false });

        output.WriteLine($"FindByEmail(ALICE@example.com): {customers.FindByEmail("ALICE@example.com")?.Name}");
        output.WriteLine($"Active customers: {string.Join(", ", customers.ActiveCustomers().Select(c => c.Name))}");
        output.WriteLine($"Swap InMemoryCustomerRepository for an EF Core or Dapper one without touching callers.");
        return Task.CompletedTask;
    }
}
