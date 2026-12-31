using DesignPatterns.Abstractions;

namespace DesignPatterns.Architectural.UnitOfWork;

public sealed record OrderLine(string Sku, int Quantity);

public sealed record Order(Guid Id, string Customer, IReadOnlyList<OrderLine> Lines);

/// <summary>Stand-in for a database with two tables.</summary>
public sealed class InMemoryDatabase
{
    public Dictionary<Guid, Order> Orders { get; } = [];

    public Dictionary<string, int> Stock { get; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// Tracks every change made during a business transaction and writes them all at once on
/// <see cref="Commit"/>, or none of them if validation fails.
/// </summary>
public sealed class UnitOfWork(InMemoryDatabase database)
{
    private readonly List<Order> _newOrders = [];
    private readonly Dictionary<string, int> _stockChanges = new(StringComparer.OrdinalIgnoreCase);

    public int PendingChanges => _newOrders.Count + _stockChanges.Count;

    public void RegisterNew(Order order)
    {
        _newOrders.Add(order);
        foreach (var line in order.Lines)
        {
            _stockChanges[line.Sku] = _stockChanges.GetValueOrDefault(line.Sku) - line.Quantity;
        }
    }

    public void Commit()
    {
        foreach (var (sku, delta) in _stockChanges)
        {
            var available = database.Stock.GetValueOrDefault(sku);
            if (available + delta < 0)
            {
                Rollback();
                throw new InvalidOperationException($"Not enough stock for {sku}: have {available}, need {-delta}. Nothing was saved.");
            }
        }

        foreach (var order in _newOrders)
        {
            database.Orders.Add(order.Id, order);
        }

        foreach (var (sku, delta) in _stockChanges)
        {
            database.Stock[sku] = database.Stock.GetValueOrDefault(sku) + delta;
        }

        Rollback();
    }

    public void Rollback()
    {
        _newOrders.Clear();
        _stockChanges.Clear();
    }
}

public sealed class UnitOfWorkDemo : IPatternDemo
{
    public string Name => "Unit of Work";

    public PatternCategory Category => PatternCategory.Architectural;

    public bool IsGangOfFour => false;

    public string Intent => "Maintain a list of objects affected by a business transaction and coordinate writing out the changes atomically.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var db = new InMemoryDatabase();
        db.Stock["LAPTOP"] = 5;
        db.Stock["DOCK"] = 1;

        var uow = new UnitOfWork(db);
        uow.RegisterNew(new Order(Guid.NewGuid(), "alice", [new("LAPTOP", 2), new("DOCK", 1)]));
        output.WriteLine($"Pending changes before commit: {uow.PendingChanges}; orders in DB: {db.Orders.Count}");
        uow.Commit();
        output.WriteLine($"Committed: orders={db.Orders.Count}, LAPTOP={db.Stock["LAPTOP"]}, DOCK={db.Stock["DOCK"]}");

        uow.RegisterNew(new Order(Guid.NewGuid(), "bob", [new("LAPTOP", 1)]));
        uow.RegisterNew(new Order(Guid.NewGuid(), "bob", [new("DOCK", 1)]));
        try
        {
            uow.Commit();
        }
        catch (InvalidOperationException ex)
        {
            output.WriteLine(ex.Message);
        }

        output.WriteLine($"After failed commit: orders={db.Orders.Count}, LAPTOP={db.Stock["LAPTOP"]} (unchanged)");
        return Task.CompletedTask;
    }
}
