using DesignPatterns.Abstractions;

namespace DesignPatterns.Distributed.TransactionalOutbox;

public sealed record OutboxMessage(Guid Id, string Type, string Payload, DateTimeOffset CreatedAt)
{
    public DateTimeOffset? ProcessedAt { get; set; }

    public int Attempts { get; set; }
}

/// <summary>Stand-in for a relational database: orders and outbox live in the same store.</summary>
public sealed class OrdersDatabase
{
    private readonly object _transaction = new();

    public Dictionary<Guid, string> Orders { get; } = [];

    public List<OutboxMessage> Outbox { get; } = [];

    /// <summary>Runs <paramref name="work"/> atomically, like a database transaction.</summary>
    public void InTransaction(Action<OrdersDatabase> work)
    {
        lock (_transaction)
        {
            var ordersBefore = new Dictionary<Guid, string>(Orders);
            var outboxBefore = Outbox.Count;
            try
            {
                work(this);
            }
            catch
            {
                Orders.Clear();
                foreach (var (k, v) in ordersBefore)
                {
                    Orders[k] = v;
                }

                Outbox.RemoveRange(outboxBefore, Outbox.Count - outboxBefore);
                throw;
            }
        }
    }
}

public interface IMessagePublisher
{
    Task PublishAsync(string type, string payload, CancellationToken cancellationToken);
}

/// <summary>Writes the business change and the event to publish in one local transaction.</summary>
public sealed class OrderPlacementService(OrdersDatabase db, TimeProvider? time = null)
{
    public Guid PlaceOrder(string description)
    {
        var id = Guid.NewGuid();
        db.InTransaction(tx =>
        {
            tx.Orders[id] = description;
            tx.Outbox.Add(new OutboxMessage(Guid.NewGuid(), "OrderPlaced", $"{{\"orderId\":\"{id}\"}}", (time ?? TimeProvider.System).GetUtcNow()));
        });
        return id;
    }
}

/// <summary>Background relay: publishes pending outbox rows and marks them processed (at-least-once delivery).</summary>
public sealed class OutboxRelay(OrdersDatabase db, IMessagePublisher publisher)
{
    public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        var published = 0;
        foreach (var message in db.Outbox.Where(m => m.ProcessedAt is null).OrderBy(m => m.CreatedAt).ToList())
        {
            message.Attempts++;
            try
            {
                await publisher.PublishAsync(message.Type, message.Payload, cancellationToken);
                message.ProcessedAt = DateTimeOffset.UtcNow;
                published++;
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                // Left unprocessed; the next relay run retries it.
                break;
            }
        }

        return published;
    }
}

public sealed class FlakyBrokerPublisher(int failFirst) : IMessagePublisher
{
    private int _calls;

    public List<string> Delivered { get; } = [];

    public Task PublishAsync(string type, string payload, CancellationToken cancellationToken)
    {
        if (++_calls <= failFirst)
        {
            throw new HttpRequestException("broker unavailable");
        }

        Delivered.Add($"{type} {payload}");
        return Task.CompletedTask;
    }
}

public sealed class TransactionalOutboxDemo : IPatternDemo
{
    public string Name => "Transactional Outbox";

    public PatternCategory Category => PatternCategory.Distributed;

    public bool IsGangOfFour => false;

    public string Intent => "Reliably publish events by storing them in the same transaction as the state change, then relaying them asynchronously.";

    public async Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var db = new OrdersDatabase();
        var broker = new FlakyBrokerPublisher(failFirst: 1);
        var service = new OrderPlacementService(db);
        var relay = new OutboxRelay(db, broker);

        service.PlaceOrder("2 x widget");
        service.PlaceOrder("1 x gadget");
        output.WriteLine($"Saved {db.Orders.Count} orders and {db.Outbox.Count} outbox rows in the same transaction.");

        output.WriteLine($"Relay run 1 (broker down): published {await relay.ProcessPendingAsync(cancellationToken)}");
        output.WriteLine($"Relay run 2 (broker back): published {await relay.ProcessPendingAsync(cancellationToken)}");
        output.WriteLine($"Pending after run 2: {db.Outbox.Count(m => m.ProcessedAt is null)}; delivered to broker: {broker.Delivered.Count}");
    }
}
